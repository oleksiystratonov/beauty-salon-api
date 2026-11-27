using AutoMapper;
using BeautySalon.Api.Common;
using BeautySalon.Api.Dtos;
using BeautySalon.Api.Models;
using BeautySalon.Api.Repositories;

namespace BeautySalon.Api.Services;

// ---------- Майстри ----------
public interface IStylistService : ICrudService<CreateStylistDto, UpdateStylistDto, StylistResponseDto> { }

public class StylistService(
    IStylistRepository repository,
    ISalonServiceRepository serviceRepository,
    IAppointmentRepository appointmentRepository,
    IMapper mapper)
    : CrudService<Stylist, CreateStylistDto, UpdateStylistDto, StylistResponseDto>(repository, mapper), IStylistService
{
    protected override string EntityName => "Майстра";

    protected override async Task ValidateAsync(Stylist entity, bool isNew)
    {
        if (entity.WorkStartHour >= entity.WorkEndHour)
            throw new BadRequestException("Початок робочого дня має бути раніше за його завершення");

        // Майстер може надавати лише існуючі послуги прейскуранта
        var found = await serviceRepository.GetByIdsAsync(entity.ServiceIds);
        var missing = entity.ServiceIds.Distinct().Except(found.Select(s => s.Id!)).ToList();
        if (missing.Count > 0)
            throw new NotFoundException($"Послуги не знайдено: {string.Join(", ", missing)}");
    }

    protected override async Task EnsureCanDeleteAsync(string id)
    {
        var active = await appointmentRepository.GetActiveByStylistAsync(id, DateTime.UtcNow, DateTime.MaxValue);
        if (active.Any(v => v.Status == VisitStatus.Booked || v.Status == VisitStatus.InService))
            throw new BusinessRuleException("Неможливо видалити майстра з активними записами");
    }
}

// ---------- Послуги прейскуранта ----------
public interface ISalonServiceCatalog : ICrudService<CreateSalonServiceDto, UpdateSalonServiceDto, SalonServiceResponseDto> { }

public class SalonServiceCatalog(
    ISalonServiceRepository repository,
    IMaterialRepository materialRepository,
    IMapper mapper)
    : CrudService<SalonService, CreateSalonServiceDto, UpdateSalonServiceDto, SalonServiceResponseDto>(repository, mapper),
      ISalonServiceCatalog
{
    protected override string EntityName => "Послугу";

    protected override async Task ValidateAsync(SalonService entity, bool isNew)
    {
        var ids = entity.Materials.Select(m => m.MaterialId).ToList();
        var found = await materialRepository.GetByIdsAsync(ids);
        var missing = ids.Distinct().Except(found.Select(m => m.Id!)).ToList();
        if (missing.Count > 0)
            throw new NotFoundException($"Матеріали не знайдено: {string.Join(", ", missing)}");
    }
}

// ---------- Склад матеріалів ----------
public interface IMaterialService : ICrudService<CreateMaterialDto, UpdateMaterialDto, MaterialResponseDto> { }

public class MaterialService(IMaterialRepository repository, IMapper mapper)
    : CrudService<Material, CreateMaterialDto, UpdateMaterialDto, MaterialResponseDto>(repository, mapper), IMaterialService
{
    protected override string EntityName => "Матеріал";
}

// ---------- Клієнти ----------
public interface IClientService : ICrudService<CreateClientDto, UpdateClientDto, ClientResponseDto> { }

public class ClientService(IClientRepository repository, IMapper mapper)
    : CrudService<Client, CreateClientDto, UpdateClientDto, ClientResponseDto>(repository, mapper), IClientService
{
    protected override string EntityName => "Клієнта";

    protected override async Task ValidateAsync(Client entity, bool isNew)
    {
        var samePhone = await repository.GetByPhoneAsync(entity.Phone);
        if (samePhone is not null && samePhone.Id != entity.Id)
            throw new BusinessRuleException($"Клієнт з телефоном {entity.Phone} вже існує");
    }
}
