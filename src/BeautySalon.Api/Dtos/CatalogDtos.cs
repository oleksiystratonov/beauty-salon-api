using System.ComponentModel.DataAnnotations;
using BeautySalon.Api.Models;

namespace BeautySalon.Api.Dtos;

/// <summary>Відповідь, що містить ідентифікатор створеного ресурсу.</summary>
public interface IHasId
{
    string Id { get; }
}

// ---------- Stylist ----------
public class CreateStylistDto
{
    [Required(ErrorMessage = "Ім'я майстра обов'язкове")]
    [StringLength(80, MinimumLength = 3)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^\+380\d{9}$", ErrorMessage = "Телефон у форматі +380XXXXXXXXX")]
    public string Phone { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string Specialization { get; set; } = string.Empty;

    [Range(1.0, 5.0, ErrorMessage = "Рейтинг від 1.0 до 5.0")]
    public double Rating { get; set; } = 5.0;

    public bool IsActive { get; set; } = true;
    public List<string> ServiceIds { get; set; } = new();
    public List<DayOfWeek> WorkingDays { get; set; } = new();

    [Range(0, 23)] public int WorkStartHour { get; set; } = 9;
    [Range(1, 24)] public int WorkEndHour { get; set; } = 20;
}

public class UpdateStylistDto : CreateStylistDto
{
    public List<DateTime> DaysOff { get; set; } = new();
}

public class StylistResponseDto : IHasId
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public double Rating { get; set; }
    public bool IsActive { get; set; }
    public List<string> ServiceIds { get; set; } = new();
    public List<DayOfWeek> WorkingDays { get; set; } = new();
    public List<DateTime> DaysOff { get; set; } = new();
    public int WorkStartHour { get; set; }
    public int WorkEndHour { get; set; }
    public decimal PenaltyEarnings { get; set; }
}

// ---------- SalonService ----------
public class MaterialNormDto
{
    [Required] public string MaterialId { get; set; } = string.Empty;
    [Range(0.01, 10000)] public double Quantity { get; set; }
}

public class CreateSalonServiceDto
{
    [Required, StringLength(100, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    [EnumDataType(typeof(ServiceCategory))]
    public ServiceCategory Category { get; set; }

    [Range(1, 100000, ErrorMessage = "Вартість від 1 до 100000 грн")]
    public decimal Price { get; set; }

    [Range(5, 480, ErrorMessage = "Тривалість від 5 до 480 хв")]
    public int DurationMinutes { get; set; }

    public bool IsAddon { get; set; }
    public List<MaterialNormDto> Materials { get; set; } = new();
}

public class UpdateSalonServiceDto : CreateSalonServiceDto { }

public class SalonServiceResponseDto : IHasId
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public ServiceCategory Category { get; set; }
    public decimal Price { get; set; }
    public int DurationMinutes { get; set; }
    public bool IsAddon { get; set; }
    public List<MaterialNormDto> Materials { get; set; } = new();
}

// ---------- Material ----------
public class CreateMaterialDto
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required, RegularExpression("^(мл|г|шт)$", ErrorMessage = "Одиниця: мл, г або шт")]
    public string Unit { get; set; } = "мл";

    [Range(0, 1_000_000)]
    public double QuantityInStock { get; set; }
}

public class UpdateMaterialDto : CreateMaterialDto { }

public class MaterialResponseDto : IHasId
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public double QuantityInStock { get; set; }
}

// ---------- Client ----------
public class CreateClientDto
{
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool HasVipCard { get; set; }
}

public class UpdateClientDto : CreateClientDto { }

public class ClientResponseDto : IHasId
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool HasVipCard { get; set; }
    public decimal BonusPoints { get; set; }
}
