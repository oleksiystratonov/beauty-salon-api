namespace Lab5.Calculators.Services;

/// <summary>
/// Сервіс №2 (варіант 27 + 5 − 30). Конвертація між °C, °F та K — розроблено за TDD (Red → Green → Refactor).
/// Температура нижча за абсолютний нуль → ArgumentOutOfRangeException.
/// </summary>
public class TemperatureConverter
{
    public const double AbsoluteZeroCelsius = -273.15;
    public const double AbsoluteZeroFahrenheit = -459.67;

    private const double FahrenheitOffset = 32.0;
    private const double FahrenheitScale = 9.0 / 5.0;
    private const double KelvinOffset = 273.15;
    private const int Precision = 2;

    /// <summary>°C → °F: F = C · 9/5 + 32.</summary>
    public double ToFahrenheit(double celsius)
    {
        EnsureNotBelow(celsius, AbsoluteZeroCelsius, nameof(celsius));
        return Round(celsius * FahrenheitScale + FahrenheitOffset);
    }

    /// <summary>°F → °C: C = (F − 32) · 5/9.</summary>
    public double ToCelsius(double fahrenheit)
    {
        EnsureNotBelow(fahrenheit, AbsoluteZeroFahrenheit, nameof(fahrenheit));
        return Round((fahrenheit - FahrenheitOffset) / FahrenheitScale);
    }

    /// <summary>°C → K: K = C + 273.15.</summary>
    public double ToKelvin(double celsius)
    {
        EnsureNotBelow(celsius, AbsoluteZeroCelsius, nameof(celsius));
        return Round(celsius + KelvinOffset);
    }

    private static void EnsureNotBelow(double value, double absoluteZero, string paramName)
    {
        if (value < absoluteZero)
            throw new ArgumentOutOfRangeException(paramName, value,
                $"Температура не може бути нижчою за абсолютний нуль ({absoluteZero})");
    }

    private static double Round(double value) => Math.Round(value, Precision);
}
