using AutoMapper;
using BeautySalon.Api.Common;
using BeautySalon.Api.Dtos;
using BeautySalon.Api.Models;
using BeautySalon.Api.Repositories;

namespace BeautySalon.Api.Services;

/// <summary>Бізнес-задача 2 «Надання комплексних послуг та списання матеріалів».</summary>
public interface IVisitProcessingService
{
    Task<AppointmentResponseDto> StartVisitAsync(string visitId);
    Task<AppointmentResponseDto> AddExtraServiceAsync(string visitId, AddExtraServiceDto dto);
    Task<AppointmentResponseDto> FinishServiceAsync(string visitId);
}

public class VisitProcessingService(
    IAppointmentRepository appointments,
    ISalonServiceRepository services,
    IMaterialRepository materials,
    IMapper mapper,
    TimeProvider clock) : IVisitProcessingService
{
    /// <summary>Фіксує прибуття клієнта: Booked → InService (лише в день запису).</summary>
    public async Task<AppointmentResponseDto> StartVisitAsync(string visitId)
    {
        var visit = await GetVisitOrThrowAsync(visitId);
        EnsureStatus(visit, VisitStatus.Booked, "розпочати");

        var now = clock.GetUtcNow().UtcDateTime;
        if (visit.StartTime.Date != now.Date)
            throw new BusinessRuleException(
                $"Візит можна розпочати лише в день запису ({visit.StartTime:dd.MM.yyyy}), сьогодні {now:dd.MM.yyyy}");

        visit.Status = VisitStatus.InService;
        visit.StartedAt = now;
        await appointments.UpdateAsync(visit);
        return mapper.Map<AppointmentResponseDto>(visit);
    }

    /// <summary>Додає супутню послугу до загального чека візиту.</summary>
    public async Task<AppointmentResponseDto> AddExtraServiceAsync(string visitId, AddExtraServiceDto dto)
    {
        var visit = await GetVisitOrThrowAsync(visitId);
        EnsureStatus(visit, VisitStatus.InService, "додати супутню послугу до");

        var extra = await services.GetByIdAsync(dto.ServiceId)
                    ?? throw new NotFoundException($"Послугу з Id '{dto.ServiceId}' не знайдено");

        if (extra.Id == visit.ServiceId)
            throw new BusinessRuleException("Основна процедура вже входить у чек візиту");

        visit.ExtraServices.Add(new VisitServiceLine { ServiceId = extra.Id!, Name = extra.Name, Price = extra.Price });
        await appointments.UpdateAsync(visit);
        return mapper.Map<AppointmentResponseDto>(visit);
    }

    /// <summary>
    /// Завершує обслуговування: списує професійні матеріали зі складу за нормами витрат
    /// основної та супутніх процедур і переводить візит у ServiceFinished.
    /// </summary>
    public async Task<AppointmentResponseDto> FinishServiceAsync(string visitId)
    {
        var visit = await GetVisitOrThrowAsync(visitId);
        EnsureStatus(visit, VisitStatus.InService, "завершити");

        // Норми витрат усіх наданих процедур
        var serviceIds = new List<string> { visit.ServiceId };
        serviceIds.AddRange(visit.ExtraServices.Select(e => e.ServiceId));
        var performed = await services.GetByIdsAsync(serviceIds);

        var required = serviceIds
            .Select(id => performed.FirstOrDefault(s => s.Id == id))
            .Where(s => s is not null)
            .SelectMany(s => s!.Materials)
            .GroupBy(n => n.MaterialId)
            .ToDictionary(g => g.Key, g => g.Sum(n => n.Quantity));

        var stock = await materials.GetByIdsAsync(required.Keys);

        // Перевірка залишків до будь-яких змін
        var shortages = required
            .Select(r => (Need: r, Item: stock.FirstOrDefault(m => m.Id == r.Key)))
            .Where(x => x.Item is null || x.Item.QuantityInStock < x.Need.Value)
            .Select(x => x.Item is null
                ? $"матеріал {x.Need.Key} відсутній"
                : $"{x.Item.Name}: потрібно {x.Need.Value} {x.Item.Unit}, на складі {x.Item.QuantityInStock}")
            .ToList();
        if (shortages.Count > 0)
            throw new BusinessRuleException("Недостатньо матеріалів на складі: " + string.Join("; ", shortages));

        // Списання
        foreach (var item in stock)
        {
            var qty = required[item.Id!];
            item.QuantityInStock = Math.Round(item.QuantityInStock - qty, 3);
            await materials.UpdateAsync(item);
            visit.UsedMaterials.Add(new UsedMaterial
            {
                MaterialId = item.Id!, Name = item.Name, Quantity = qty, Unit = item.Unit
            });
        }

        visit.TotalAmount = visit.ServicesTotal;
        visit.Status = VisitStatus.ServiceFinished;
        visit.FinishedAt = clock.GetUtcNow().UtcDateTime;
        await appointments.UpdateAsync(visit);
        return mapper.Map<AppointmentResponseDto>(visit);
    }

    private async Task<AppointmentVisit> GetVisitOrThrowAsync(string id) =>
        await appointments.GetByIdAsync(id) ?? throw new NotFoundException($"Візит з Id '{id}' не знайдено");

    private static void EnsureStatus(AppointmentVisit visit, VisitStatus expected, string action)
    {
        if (visit.Status != expected)
            throw new BusinessRuleException(
                $"Неможливо {action} візит у статусі {visit.Status} (очікується {expected})");
    }
}
