namespace Lab5.Calculators.Services;

/// <summary>Сервіс №2 (варіант 27 + 5 − 30). Конвертація між °C, °F та K — розробка за TDD.</summary>
public class TemperatureConverter
{
    private const double FahrenheitOffset = 32.0;
    private const double FahrenheitScale = 9.0 / 5.0;
    private const int Precision = 2;

    /// <summary>°C → °F: F = C · 9/5 + 32.</summary>
    public double ToFahrenheit(double celsius) =>
        Round(celsius * FahrenheitScale + FahrenheitOffset);

    /// <summary>°F → °C: C = (F − 32) · 5/9 (обернена формула з тими самими константами).</summary>
    public double ToCelsius(double fahrenheit) =>
        Round((fahrenheit - FahrenheitOffset) / FahrenheitScale);

    public double ToKelvin(double celsius)
    {
        throw new NotImplementedException();
    }

    private static double Round(double value) => Math.Round(value, Precision);
}
