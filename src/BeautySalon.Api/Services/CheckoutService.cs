using BeautySalon.Api.Common;
using BeautySalon.Api.Dtos;
using BeautySalon.Api.Models;
using BeautySalon.Api.Repositories;
using BeautySalon.Api.Services.Pricing;

namespace BeautySalon.Api.Services;

/// <summary>Бізнес-задача 3 «Розрахунок на касі з урахуванням авансу та програми лояльності».</summary>
public interface ICheckoutService
{
    Task<CheckoutResultDto> CheckoutAsync(string visitId, CheckoutDto dto);
    Task<NoShowResultDto> MarkNoShowAsync(string visitId);

    /// <summary>Касовий звіт за період (LINQ-агрегація закритих візитів).</summary>
    Task<RevenueSummaryDto> GetRevenueSummaryAsync(DateTime from, DateTime to);

    /// <summary>Майстер з найбільшою виручкою за період.</summary>
    Task<TopStylistDto> GetTopStylistAsync(DateTime from, DateTime to);
}

public class CheckoutService(
    IAppointmentRepository appointments,
    IClientRepository clients,
    IStylistRepository stylists,
    IPricingCreatorSelector pricingSelector,
    TimeProvider clock) : ICheckoutService
{
    public const decimal CashbackRate = 0.03m;         // кешбек 3% бонусними балами

    public async Task<CheckoutResultDto> CheckoutAsync(string visitId, CheckoutDto dto)
    {
        if (dto.HomeCosmeticsAmount < 0)
            throw new BadRequestException("Сума домашньої косметики не може бути від'ємною");

        var visit = await appointments.GetByIdAsync(visitId)
                    ?? throw new NotFoundException($"Візит з Id '{visitId}' не знайдено");
        if (visit.Status != VisitStatus.ServiceFinished)
            throw new BusinessRuleException(
                $"Розрахунок можливий лише для візиту у статусі ServiceFinished (поточний: {visit.Status})");

        var client = await clients.GetByIdAsync(visit.ClientId)
                     ?? throw new NotFoundException($"Клієнта з Id '{visit.ClientId}' не знайдено");

        // Розрахунок чека: Factory Method (ЛР7) — творець обирається за типом клієнта,
        // а конкретну політику ціноутворення створює його фабричний метод
        var price = pricingSelector.For(client).PriceVisit(visit, dto.HomeCosmeticsAmount);
        var servicesTotal = price.ServicesTotal;
        var servicesDiscount = price.ServicesDiscount;
        var cosmeticsDiscount = price.CosmeticsDiscount;
        var total = price.Total;

        // Фінал = ЗагальнаВартість − Аванс
        var amountToPay = Math.Max(0, total - visit.DepositAmount);
        var cashback = Math.Round(total * CashbackRate, 2);

        // Зміна станів
        visit.HomeCosmeticsAmount = dto.HomeCosmeticsAmount;
        visit.DiscountAmount = servicesDiscount + cosmeticsDiscount;
        visit.TotalAmount = total;
        visit.AmountToPay = amountToPay;
        visit.CashbackPoints = cashback;
        visit.Status = VisitStatus.Completed;
        visit.PaidAt = clock.GetUtcNow().UtcDateTime;
        client.BonusPoints += cashback;

        await appointments.UpdateAsync(visit);
        await clients.UpdateAsync(client);

        return new CheckoutResultDto
        {
            VisitId = visit.Id!,
            IsVipClient = client.HasVipCard,
            PricingPolicy = price.PolicyName,
            ServicesTotal = servicesTotal,
            ServicesDiscount = servicesDiscount,
            HomeCosmeticsAmount = dto.HomeCosmeticsAmount,
            CosmeticsDiscount = cosmeticsDiscount,
            TotalAmount = total,
            DepositDeducted = visit.DepositAmount,
            AmountToPay = amountToPay,
            CashbackPoints = cashback,
            ClientBonusBalance = client.BonusPoints,
            Status = visit.Status
        };
    }

    /// <summary>Неявка без попередження: аванс не повертається і списується як штраф на користь майстра.</summary>
    public async Task<NoShowResultDto> MarkNoShowAsync(string visitId)
    {
        var visit = await appointments.GetByIdAsync(visitId)
                    ?? throw new NotFoundException($"Візит з Id '{visitId}' не знайдено");
        if (visit.Status != VisitStatus.Booked)
            throw new BusinessRuleException($"No-Show можна зафіксувати лише для запису у статусі Booked (поточний: {visit.Status})");

        if (clock.GetUtcNow().UtcDateTime < visit.StartTime)
            throw new BusinessRuleException("Час запису ще не настав — неявку фіксувати зарано");

        var stylist = await stylists.GetByIdAsync(visit.StylistId)
                      ?? throw new NotFoundException($"Майстра з Id '{visit.StylistId}' не знайдено");

        stylist.PenaltyEarnings += visit.DepositAmount;
        visit.Status = VisitStatus.NoShow;
        visit.AmountToPay = 0;

        await stylists.UpdateAsync(stylist);
        await appointments.UpdateAsync(visit);

        return new NoShowResultDto
        {
            VisitId = visit.Id!,
            RetainedDeposit = visit.DepositAmount,
            StylistId = stylist.Id!,
            StylistPenaltyEarnings = stylist.PenaltyEarnings,
            Status = visit.Status
        };
    }

    public async Task<RevenueSummaryDto> GetRevenueSummaryAsync(DateTime from, DateTime to)
    {
        var (start, end) = ValidatePeriod(from, to);
        var visits = (await appointments.GetAllAsync())
            .Where(v => v.StartTime >= start && v.StartTime < end)
            .ToList();

        var completed = visits.Where(v => v.Status == VisitStatus.Completed).ToList();
        var noShows = visits.Where(v => v.Status == VisitStatus.NoShow).ToList();
        var closed = completed.Count + noShows.Count;

        return new RevenueSummaryDto
        {
            From = start,
            To = end,
            CompletedVisits = completed.Count,
            TotalRevenue = completed.Sum(v => v.TotalAmount),
            AverageCheck = completed.Count == 0 ? 0 : Math.Round(completed.Average(v => v.TotalAmount), 2),
            MaxCheck = completed.Count == 0 ? 0 : completed.Max(v => v.TotalAmount),
            TotalDiscounts = completed.Sum(v => v.DiscountAmount),
            TotalCashback = completed.Sum(v => v.CashbackPoints),
            NoShowCount = noShows.Count,
            RetainedDeposits = noShows.Sum(v => v.DepositAmount),
            NoShowRatePercent = closed == 0 ? 0 : Math.Round(100m * noShows.Count / closed, 1)
        };
    }

    public async Task<TopStylistDto> GetTopStylistAsync(DateTime from, DateTime to)
    {
        var (start, end) = ValidatePeriod(from, to);
        var top = (await appointments.GetAllAsync())
            .Where(v => v.Status == VisitStatus.Completed && v.StartTime >= start && v.StartTime < end)
            .GroupBy(v => v.StylistId)
            .Select(g => new { StylistId = g.Key, Revenue = g.Sum(v => v.TotalAmount), Visits = g.Count() })
            .OrderByDescending(x => x.Revenue)
            .ThenByDescending(x => x.Visits)
            .FirstOrDefault()
            ?? throw new NotFoundException("За вказаний період немає оплачених візитів");

        var stylist = await stylists.GetByIdAsync(top.StylistId)
                      ?? throw new NotFoundException($"Майстра з Id '{top.StylistId}' не знайдено");

        return new TopStylistDto
        {
            StylistId = top.StylistId,
            FullName = stylist.FullName,
            Revenue = top.Revenue,
            CompletedVisits = top.Visits
        };
    }

    private static (DateTime Start, DateTime End) ValidatePeriod(DateTime from, DateTime to)
    {
        var start = TimeUtils.ToUtc(from);
        var end = TimeUtils.ToUtc(to);
        if (start >= end)
            throw new BadRequestException("Початок періоду має бути раніше за його завершення");
        if ((end - start).TotalDays > 366)
            throw new BadRequestException("Звітний період не може перевищувати 1 рік");
        return (start, end);
    }
}
