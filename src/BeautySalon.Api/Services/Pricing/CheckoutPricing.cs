using BeautySalon.Api.Models;

namespace BeautySalon.Api.Services.Pricing;

/// <summary>Результат розрахунку чека політикою ціноутворення.</summary>
public record PricingResult(
    string PolicyName,
    decimal ServicesTotal,
    decimal ServicesDiscount,
    decimal CosmeticsAmount,
    decimal CosmeticsDiscount)
{
    public decimal Total => ServicesTotal - ServicesDiscount + CosmeticsAmount - CosmeticsDiscount;
}

// ---------------- Product ----------------

/// <summary>Продукт Factory Method: політика розрахунку чека на касі.</summary>
public interface ICheckoutPricing
{
    string Name { get; }
    PricingResult Calculate(decimal servicesTotal, decimal homeCosmetics);
}

/// <summary>Конкретний продукт: звичайний клієнт — без знижок.</summary>
public class RegularCheckoutPricing : ICheckoutPricing
{
    public string Name => "Regular";

    public PricingResult Calculate(decimal servicesTotal, decimal homeCosmetics) =>
        new(Name, servicesTotal, 0m, homeCosmetics, 0m);
}

/// <summary>Конкретний продукт: картка «VIP Client» — 10% на послуги, 5% на домашню косметику.</summary>
public class VipCheckoutPricing : ICheckoutPricing
{
    public const decimal ServicesDiscountRate = 0.10m;
    public const decimal CosmeticsDiscountRate = 0.05m;

    public string Name => "VIP Client";

    public PricingResult Calculate(decimal servicesTotal, decimal homeCosmetics) =>
        new(Name,
            servicesTotal, Math.Round(servicesTotal * ServicesDiscountRate, 2),
            homeCosmetics, Math.Round(homeCosmetics * CosmeticsDiscountRate, 2));
}

// ---------------- Creator ----------------

/// <summary>
/// Творець Factory Method. Містить спільний алгоритм розрахунку (PriceVisit),
/// а вибір конкретної політики делегує підкласам через фабричний метод CreatePricing().
/// </summary>
public abstract class CheckoutPricingCreator
{
    /// <summary>Фабричний метод.</summary>
    protected abstract ICheckoutPricing CreatePricing();

    public PricingResult PriceVisit(AppointmentVisit visit, decimal homeCosmetics)
    {
        var pricing = CreatePricing();
        return pricing.Calculate(visit.ServicesTotal, homeCosmetics);
    }
}

/// <summary>Конкретний творець для звичайних клієнтів.</summary>
public class RegularPricingCreator : CheckoutPricingCreator
{
    protected override ICheckoutPricing CreatePricing() => new RegularCheckoutPricing();
}

/// <summary>Конкретний творець для власників картки «VIP Client».</summary>
public class VipPricingCreator : CheckoutPricingCreator
{
    protected override ICheckoutPricing CreatePricing() => new VipCheckoutPricing();
}

/// <summary>Обирає конкретного творця залежно від параметрів запиту (тип клієнта).</summary>
public interface IPricingCreatorSelector
{
    CheckoutPricingCreator For(Client client);
}

public class PricingCreatorSelector : IPricingCreatorSelector
{
    public CheckoutPricingCreator For(Client client) =>
        client.HasVipCard ? new VipPricingCreator() : new RegularPricingCreator();
}
