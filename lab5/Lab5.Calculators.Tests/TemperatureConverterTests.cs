using Lab5.Calculators.Services;

namespace Lab5.Calculators.Tests;

public class TemperatureConverterTests
{
    private readonly TemperatureConverter _converter = new();

    // Цикл 1: °C → °F
    [Theory]
    [InlineData(0, 32)]
    [InlineData(100, 212)]
    [InlineData(-40, -40)]
    [InlineData(36.6, 97.88)]
    public void ToFahrenheit_ValidCelsius_ReturnsFahrenheit(double celsius, double expected)
    {
        var result = _converter.ToFahrenheit(celsius);
        Assert.Equal(expected, result, precision: 2);
    }
}
