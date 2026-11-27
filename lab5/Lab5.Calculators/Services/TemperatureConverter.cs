namespace Lab5.Calculators.Services;

/// <summary>Сервіс №2 (варіант 27 + 5 − 30). Конвертація між °C, °F та K — розробка за TDD.</summary>
public class TemperatureConverter
{
    private const double FahrenheitOffset = 32.0;
    private const double FahrenheitScale = 9.0 / 5.0;
    private const int Precision = 2;

    /// <summary>°C → °F: F = C · 9/5 + 32.</summary>
    public double ToFahrenheit(double celsius) =>
        Math.Round(celsius * FahrenheitScale + FahrenheitOffset, Precision);

    public double ToCelsius(double fahrenheit)
    {
        throw new NotImplementedException();
    }
}
