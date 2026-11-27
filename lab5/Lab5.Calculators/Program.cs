using Lab5.Calculators.Services;

Console.OutputEncoding = System.Text.Encoding.UTF8;
var calculator = new InterestCalculator();

Console.WriteLine("=== InterestCalculator (варіант 27) ===");
Console.WriteLine(calculator.FormatReport(10_000m, 12.5m, 3));
Console.WriteLine($"Складні відсотки (щомісячна капіталізація): {calculator.CalculateCompoundInterest(10_000m, 12.5m, 3)} грн");
Console.WriteLine($"Років до подвоєння під 14%: {calculator.YearsToReachTarget(10_000m, 14m, 20_000m)}");

try
{
    calculator.CalculateInterest(-500m, 10m, 1);
}
catch (ArgumentException ex)
{
    Console.WriteLine($"Помилка: {ex.Message}");
}

Console.WriteLine();
Console.WriteLine("=== TemperatureConverter (TDD, сервіс №2) ===");
var converter = new TemperatureConverter();
Console.WriteLine($"36.6 °C = {converter.ToFahrenheit(36.6)} °F");
Console.WriteLine($"451 °F = {converter.ToCelsius(451)} °C");
Console.WriteLine($"-273.15 °C = {converter.ToKelvin(-273.15)} K");
