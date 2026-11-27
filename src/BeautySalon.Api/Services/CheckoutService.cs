using BeautySalon.Api.Common;
using BeautySalon.Api.Dtos;
using BeautySalon.Api.Models;
using BeautySalon.Api.Repositories;

namespace BeautySalon.Api.Services;

/// <summary>Бізнес-задача 3 «Розрахунок на касі з урахуванням авансу та програми лояльності».</summary>
public interface ICheckoutService
{
    Task<CheckoutResultDto> CheckoutAsync(string visitId, CheckoutDto dto);
    Task<NoShowResultDto> MarkNoShowAsync(string visitId);
}

public class CheckoutService(
    IAppointmentRepository appointments,
    IClientRepository clients,
    IStylistRepository stylists,
    TimeProvider clock) : ICheckoutService
{
    public const decimal VipServicesDiscount = 0.10m;  // 10% на всі послуги
    public const decimal VipCosmeticsDiscount = 0.05m; // 5% на домашню косметику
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

        // Розрахунок чека
        var servicesTotal = visit.ServicesTotal;
        var servicesDiscount = client.HasVipCard ? Math.Round(servicesTotal * VipServicesDiscount, 2) : 0m;
        var cosmeticsDiscount = client.HasVipCard ? Math.Round(dto.HomeCosmeticsAmount * VipCosmeticsDiscount, 2) : 0m;
        var total = servicesTotal - servicesDiscount + dto.HomeCosmeticsAmount - cosmeticsDiscount;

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
}
