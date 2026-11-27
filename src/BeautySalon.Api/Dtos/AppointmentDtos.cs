using System.ComponentModel.DataAnnotations;
using BeautySalon.Api.Models;

namespace BeautySalon.Api.Dtos;

/// <summary>Запит бізнес-задачі 1: онлайн-запис на послугу до майстра.</summary>
public class BookAppointmentDto
{
    public string ClientId { get; set; } = string.Empty;
    public string StylistId { get; set; } = string.Empty;
    public string ServiceId { get; set; } = string.Empty;

    /// <summary>Початок процедури (UTC), наприклад 2026-12-01T10:00:00Z.</summary>
    public DateTime StartTime { get; set; }

    /// <summary>Сума внесеного авансу (не менше 20% вартості послуги).</summary>
    public decimal DepositAmount { get; set; }

    public string? Notes { get; set; }
}

public class UpdateAppointmentDto
{
    [StringLength(500)]
    public string? Notes { get; set; }
}

/// <summary>Запит бізнес-задачі 2: додавання супутньої послуги під час візиту.</summary>
public class AddExtraServiceDto
{
    [Required(ErrorMessage = "Вкажіть ідентифікатор супутньої послуги")]
    public string ServiceId { get; set; } = string.Empty;
}

/// <summary>Запит бізнес-задачі 3: розрахунок на касі.</summary>
public class CheckoutDto
{
    /// <summary>Вартість придбаної домашньої косметики.</summary>
    [Range(0, 100000, ErrorMessage = "Сума косметики від 0 до 100000 грн")]
    public decimal HomeCosmeticsAmount { get; set; }
}

public class VisitServiceLineDto
{
    public string ServiceId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
}

public class UsedMaterialDto
{
    public string MaterialId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public double Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
}

public class AppointmentResponseDto : IHasId
{
    public string Id { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string StylistId { get; set; } = string.Empty;
    public string ServiceId { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public decimal BasePrice { get; set; }
    public decimal DepositAmount { get; set; }
    public VisitStatus Status { get; set; }
    public string? Notes { get; set; }
    public List<VisitServiceLineDto> ExtraServices { get; set; } = new();
    public List<UsedMaterialDto> UsedMaterials { get; set; } = new();
    public decimal HomeCosmeticsAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal AmountToPay { get; set; }
    public decimal CashbackPoints { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public DateTime? PaidAt { get; set; }
}

/// <summary>Результат розрахунку на касі (чек).</summary>
public class CheckoutResultDto
{
    public string VisitId { get; set; } = string.Empty;
    public bool IsVipClient { get; set; }
    public string PricingPolicy { get; set; } = string.Empty;
    public decimal ServicesTotal { get; set; }
    public decimal ServicesDiscount { get; set; }
    public decimal HomeCosmeticsAmount { get; set; }
    public decimal CosmeticsDiscount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal DepositDeducted { get; set; }
    public decimal AmountToPay { get; set; }
    public decimal CashbackPoints { get; set; }
    public decimal ClientBonusBalance { get; set; }
    public VisitStatus Status { get; set; }
}

/// <summary>Касовий звіт за період.</summary>
public class RevenueSummaryDto
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public int CompletedVisits { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal AverageCheck { get; set; }
    public decimal MaxCheck { get; set; }
    public decimal TotalDiscounts { get; set; }
    public decimal TotalCashback { get; set; }
    public int NoShowCount { get; set; }
    public decimal RetainedDeposits { get; set; }
    public decimal NoShowRatePercent { get; set; }
}

public class TopStylistDto
{
    public string StylistId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
    public int CompletedVisits { get; set; }
}

/// <summary>Результат фіксації неявки клієнта.</summary>
public class NoShowResultDto
{
    public string VisitId { get; set; } = string.Empty;
    public decimal RetainedDeposit { get; set; }
    public string StylistId { get; set; } = string.Empty;
    public decimal StylistPenaltyEarnings { get; set; }
    public VisitStatus Status { get; set; }
}
