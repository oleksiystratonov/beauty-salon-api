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

    // Цикл 2: °F → °C
    [Theory]
    [InlineData(32, 0)]
    [InlineData(212, 100)]
    [InlineData(451, 232.78)]
    [InlineData(-40, -40)]
    public void ToCelsius_ValidFahrenheit_ReturnsCelsius(double fahrenheit, double expected)
    {
        var result = _converter.ToCelsius(fahrenheit);
        Assert.Equal(expected, result, precision: 2);
    }

    [Fact]
    public void ToCelsius_RoundTrip_ReturnsOriginalValue()
    {
        var celsius = _converter.ToCelsius(_converter.ToFahrenheit(25));
        Assert.Equal(25, celsius, precision: 2);
    }
}
