using AutoMapper;
using BeautySalon.Api.Dtos;
using BeautySalon.Api.Models;

namespace BeautySalon.Api.Mapping;

/// <summary>Профіль AutoMapper: перетворення DTO ↔ моделі документів MongoDB.</summary>
public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // Stylist
        CreateMap<CreateStylistDto, Stylist>();
        CreateMap<UpdateStylistDto, Stylist>();
        CreateMap<Stylist, StylistResponseDto>();

        // SalonService + норми матеріалів
        CreateMap<MaterialNormDto, MaterialNorm>().ReverseMap();
        CreateMap<CreateSalonServiceDto, SalonService>();
        CreateMap<UpdateSalonServiceDto, SalonService>();
        CreateMap<SalonService, SalonServiceResponseDto>();

        // Material
        CreateMap<CreateMaterialDto, Material>();
        CreateMap<UpdateMaterialDto, Material>();
        CreateMap<Material, MaterialResponseDto>();

        // Client (BonusPoints змінюється лише бізнес-логікою каси)
        CreateMap<CreateClientDto, Client>();
        CreateMap<UpdateClientDto, Client>();
        CreateMap<Client, ClientResponseDto>();

        // AppointmentVisit
        CreateMap<BookAppointmentDto, AppointmentVisit>()
            .ForMember(d => d.DepositAmount, o => o.Ignore())
            .ForMember(d => d.StartTime, o => o.Ignore());
        CreateMap<UpdateAppointmentDto, AppointmentVisit>();
        CreateMap<VisitServiceLine, VisitServiceLineDto>();
        CreateMap<UsedMaterial, UsedMaterialDto>();
        CreateMap<AppointmentVisit, AppointmentResponseDto>();

        // AppUser
        CreateMap<AppUser, UserResponseDto>();
    }
}
