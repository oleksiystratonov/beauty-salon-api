using BeautySalon.Api.Dtos;
using FluentValidation;

namespace BeautySalon.Api.Validators;

/// <summary>FluentValidation-правила для клієнта (з регулярними виразами).</summary>
public class CreateClientDtoValidator : AbstractValidator<CreateClientDto>
{
    public CreateClientDtoValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("ПІБ клієнта обов'язкове")
            .Length(3, 80)
            .Matches(@"^[\p{L}\s'\-]+$").WithMessage("ПІБ може містити лише літери, пробіл, апостроф і дефіс");

        RuleFor(x => x.Phone)
            .NotEmpty()
            .Matches(@"^\+380\d{9}$").WithMessage("Телефон у форматі +380XXXXXXXXX");

        RuleFor(x => x.Email)
            .NotEmpty()
            .Matches(@"^[^@\s]+@[^@\s]+\.[a-z]{2,}$").WithMessage("Некоректний email");
    }
}

public class UpdateClientDtoValidator : AbstractValidator<UpdateClientDto>
{
    public UpdateClientDtoValidator() => Include(new CreateClientDtoValidator());
}

/// <summary>FluentValidation-правила для запиту бронювання.</summary>
public class BookAppointmentDtoValidator : AbstractValidator<BookAppointmentDto>
{
    private const string ObjectIdPattern = "^[a-fA-F0-9]{24}$";

    public BookAppointmentDtoValidator()
    {
        RuleFor(x => x.ClientId).Matches(ObjectIdPattern).WithMessage("ClientId має бути ObjectId (24 hex)");
        RuleFor(x => x.StylistId).Matches(ObjectIdPattern).WithMessage("StylistId має бути ObjectId (24 hex)");
        RuleFor(x => x.ServiceId).Matches(ObjectIdPattern).WithMessage("ServiceId має бути ObjectId (24 hex)");
        RuleFor(x => x.StartTime).NotEmpty().WithMessage("Вкажіть час початку процедури");
        RuleFor(x => x.DepositAmount).GreaterThan(0).WithMessage("Аванс обов'язковий");
        RuleFor(x => x.Notes).MaximumLength(500);
    }
}
