using System.Globalization;

namespace Lab5.Calculators.Services;

/// <summary>
/// Варіант 27. InterestCalculator — розрахунок відсотків за депозитом.
/// Некоректні аргументи (сума ≤ 0, ставка поза 0–100%, строк поза 0–100 років) → ArgumentException.
/// </summary>
public class InterestCalculator
{
    public const int MaxYears = 100;
    public const decimal MaxRate = 100m;

    private static readonly IReadOnlyDictionary<string, decimal> StandardRates =
        new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
        {
            ["Standard"] = 12.5m,
            ["Savings"] = 14.0m,
            ["Premium"] = 16.0m
        };

    /// <summary>Прості відсотки: I = P · r/100 · t.</summary>
    public decimal CalculateInterest(decimal amount, decimal rate, int years)
    {
        Validate(amount, rate, years);
        return Math.Round(amount * rate / 100m * years, 2);
    }

    /// <summary>Складні відсотки з капіталізацією n разів на рік: I = P·(1 + r/n)^(n·t) − P.</summary>
    public decimal CalculateCompoundInterest(decimal amount, decimal rate, int years, int periodsPerYear = 12)
    {
        Validate(amount, rate, years);
        if (periodsPerYear is < 1 or > 365)
            throw new ArgumentException("Кількість капіталізацій на рік має бути від 1 до 365", nameof(periodsPerYear));

        var factor = Math.Pow(1 + (double)rate / 100 / periodsPerYear, periodsPerYear * years);
        return Math.Round(amount * (decimal)factor - amount, 2);
    }

    /// <summary>Підсумкова сума на рахунку після строку депозиту.</summary>
    public decimal GetTotalAmount(decimal amount, decimal rate, int years, bool compound = false) =>
        amount + (compound ? CalculateCompoundInterest(amount, rate, years) : CalculateInterest(amount, rate, years));

    /// <summary>Мінімальна кількість повних років для досягнення цільової суми (щорічна капіталізація).</summary>
    public int YearsToReachTarget(decimal amount, decimal rate, decimal target)
    {
        Validate(amount, rate, 0);
        if (rate == 0)
            throw new ArgumentException("За нульової ставки цільова сума недосяжна", nameof(rate));
        if (target <= amount)
            return 0;

        var years = 0;
        var balance = amount;
        while (balance < target)
        {
            balance += balance * rate / 100m;
            years++;
            if (years > MaxYears)
                throw new ArgumentException("Цільова сума недосяжна за 100 років", nameof(target));
        }
        return years;
    }

    /// <summary>Текстовий звіт для клієнта.</summary>
    public string FormatReport(decimal amount, decimal rate, int years)
    {
        var interest = CalculateInterest(amount, rate, years);
        var uk = CultureInfo.InvariantCulture;
        return $"Депозит {amount.ToString("F2", uk)} грн під {rate.ToString("0.##", uk)}% на {years} р.: " +
               $"відсотки {interest.ToString("F2", uk)} грн, разом {(amount + interest).ToString("F2", uk)} грн";
    }

    /// <summary>Довідник стандартних ставок (один спільний екземпляр).</summary>
    public IReadOnlyDictionary<string, decimal> GetStandardRates() => StandardRates;

    /// <summary>Ставка депозитного продукту або null, якщо продукт невідомий.</summary>
    public decimal? FindStandardRate(string? product) =>
        product is not null && StandardRates.TryGetValue(product, out var rate) ? rate : null;

    private static void Validate(decimal amount, decimal rate, int years)
    {
        if (amount <= 0)
            throw new ArgumentException("Сума депозиту має бути більшою за нуль", nameof(amount));
        if (rate < 0 || rate > MaxRate)
            throw new ArgumentException("Відсоткова ставка має бути в межах 0–100%", nameof(rate));
        if (years < 0 || years > MaxYears)
            throw new ArgumentException("Строк депозиту має бути в межах 0–100 років", nameof(years));
    }
}
