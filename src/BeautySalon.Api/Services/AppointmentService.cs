using AutoMapper;
using BeautySalon.Api.Common;
using BeautySalon.Api.Dtos;
using BeautySalon.Api.Models;
using BeautySalon.Api.Repositories;

namespace BeautySalon.Api.Services;

/// <summary>Записи клієнтів: CRUD та бізнес-задача 1 «Онлайн-запис на послугу до майстра».</summary>
public interface IAppointmentService
{
    Task<List<AppointmentResponseDto>> GetAllAsync();
    Task<AppointmentResponseDto> GetByIdAsync(string id);
    Task<AppointmentResponseDto> BookAppointmentAsync(BookAppointmentDto dto);
    Task<AppointmentResponseDto> UpdateAsync(string id, UpdateAppointmentDto dto);
    Task DeleteAsync(string id);
}

public class AppointmentService(
    IAppointmentRepository appointments,
    IClientRepository clients,
    IStylistRepository stylists,
    ISalonServiceRepository services,
    IMapper mapper,
    TimeProvider clock) : IAppointmentService
{
    /// <summary>Обов'язковий аванс — 20% вартості послуги.</summary>
    public const decimal DepositRate = 0.20m;

    public async Task<List<AppointmentResponseDto>> GetAllAsync() =>
        mapper.Map<List<AppointmentResponseDto>>(await appointments.GetAllAsync());

    public async Task<AppointmentResponseDto> GetByIdAsync(string id) =>
        mapper.Map<AppointmentResponseDto>(await GetVisitOrThrowAsync(id));

    public async Task<AppointmentResponseDto> BookAppointmentAsync(BookAppointmentDto dto)
    {
        // 1. Завантаження сутностей
        var client = await clients.GetByIdAsync(dto.ClientId)
                     ?? throw new NotFoundException($"Клієнта з Id '{dto.ClientId}' не знайдено");
        var stylist = await stylists.GetByIdAsync(dto.StylistId)
                      ?? throw new NotFoundException($"Майстра з Id '{dto.StylistId}' не знайдено");
        var service = await services.GetByIdAsync(dto.ServiceId)
                      ?? throw new NotFoundException($"Послугу з Id '{dto.ServiceId}' не знайдено");

        var start = TimeUtils.ToUtc(dto.StartTime);
        var end = start.AddMinutes(service.DurationMinutes); // тривалість за регламентом процедури

        // 2. Перевірка бізнес-правил
        if (start <= clock.GetUtcNow().UtcDateTime)
            throw new BadRequestException("Неможливо записатися на час, що вже минув");

        if (service.IsAddon)
            throw new BusinessRuleException($"«{service.Name}» — супутня послуга, вона додається лише під час візиту");

        if (!stylist.ServiceIds.Contains(service.Id!))
            throw new BusinessRuleException($"Майстер {stylist.FullName} не надає послугу «{service.Name}»");

        if (!stylist.IsWorkingDay(start))
            throw new BusinessRuleException($"Майстер {stylist.FullName} не працює {start:dd.MM.yyyy} (IsWorkingDay == false)");

        var dayStart = start.Date.AddHours(stylist.WorkStartHour);
        var dayEnd = start.Date.AddHours(stylist.WorkEndHour);
        if (start < dayStart || end > dayEnd)
            throw new BusinessRuleException(
                $"Процедура ({service.DurationMinutes} хв) виходить за межі робочого часу майстра " +
                $"{stylist.WorkStartHour:00}:00–{stylist.WorkEndHour:00}:00");

        var overlapping = await appointments.GetActiveByStylistAsync(stylist.Id!, start, end);
        if (overlapping.Count > 0)
            throw new BusinessRuleException(
                $"Слот {start:HH:mm}–{end:HH:mm} у майстра вже зайнятий (запис {overlapping[0].Id})");

        // 3. Розрахунок авансу
        var requiredDeposit = Math.Round(service.Price * DepositRate, 2);
        if (dto.DepositAmount < requiredDeposit)
            throw new BusinessRuleException(
                $"Для фіксації броні потрібен аванс 20% — {requiredDeposit} грн (внесено {dto.DepositAmount} грн)");

        // 4. Створення запису у статусі Booked — інтервал блокується для повторного вибору
        var visit = mapper.Map<AppointmentVisit>(dto);
        visit.ClientId = client.Id!;
        visit.ServiceName = service.Name;
        visit.StartTime = start;
        visit.EndTime = end;
        visit.BasePrice = service.Price;
        visit.DepositAmount = dto.DepositAmount;
        visit.Status = VisitStatus.Booked;
        visit.CreatedAt = clock.GetUtcNow().UtcDateTime;

        // 5. Збереження
        await appointments.CreateAsync(visit);
        return mapper.Map<AppointmentResponseDto>(visit);
    }

    public async Task<AppointmentResponseDto> UpdateAsync(string id, UpdateAppointmentDto dto)
    {
        var visit = await GetVisitOrThrowAsync(id);
        mapper.Map(dto, visit);
        await appointments.UpdateAsync(visit);
        return mapper.Map<AppointmentResponseDto>(visit);
    }

    public async Task DeleteAsync(string id)
    {
        var visit = await GetVisitOrThrowAsync(id);
        if (visit.Status is VisitStatus.InService or VisitStatus.ServiceFinished)
            throw new BusinessRuleException("Неможливо видалити візит, що зараз обслуговується");
        await appointments.DeleteAsync(id);
    }

    private async Task<AppointmentVisit> GetVisitOrThrowAsync(string id) =>
        await appointments.GetByIdAsync(id) ?? throw new NotFoundException($"Візит з Id '{id}' не знайдено");
}

public static class TimeUtils
{
    /// <summary>Час без зазначеної зони трактується як UTC.</summary>
    public static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
