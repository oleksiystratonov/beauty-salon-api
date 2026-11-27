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

    // Цикл 3: °C → K та абсолютний нуль
    [Theory]
    [InlineData(0, 273.15)]
    [InlineData(-273.15, 0)]
    [InlineData(100, 373.15)]
    public void ToKelvin_ValidCelsius_ReturnsKelvin(double celsius, double expected)
    {
        Assert.Equal(expected, _converter.ToKelvin(celsius), precision: 2);
    }

    [Fact]
    public void ToKelvin_BelowAbsoluteZero_ThrowsArgumentOutOfRange()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => _converter.ToKelvin(-273.16));
        Assert.Equal("celsius", ex.ParamName);
    }

    [Fact]
    public void ToFahrenheit_BelowAbsoluteZero_ThrowsArgumentOutOfRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _converter.ToFahrenheit(-300));
    }

    [Fact]
    public void ToCelsius_BelowAbsoluteZeroFahrenheit_ThrowsArgumentOutOfRange()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => _converter.ToCelsius(-459.68));
        Assert.Equal("fahrenheit", ex.ParamName);
    }
}
