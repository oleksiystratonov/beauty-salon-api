using Lab5.Calculators.Services;

namespace Lab5.Calculators.Tests;

/// <summary>Unit-тести InterestCalculator за структурою AAA (Arrange – Act – Assert).</summary>
public class InterestCalculatorTests
{
    private readonly InterestCalculator _calculator = new();

    // ---------- [Fact]: конкретний сценарій без параметрів ----------

    [Fact]
    public void CalculateInterest_StandardDeposit_ReturnsSimpleInterest()
    {
        // Arrange
        const decimal amount = 10_000m, rate = 12.5m;
        const int years = 3;

        // Act
        var interest = _calculator.CalculateInterest(amount, rate, years);

        // Assert — перевірка значень (Equality)
        Assert.Equal(3_750m, interest);
        Assert.NotEqual(0m, interest);
    }

    [Fact]
    public void CalculateCompoundInterest_MonthlyCapitalization_IsGreaterThanSimple()
    {
        // Arrange
        const decimal amount = 10_000m, rate = 12.5m;

        // Act
        var simple = _calculator.CalculateInterest(amount, rate, 3);
        var compound = _calculator.CalculateCompoundInterest(amount, rate, 3);

        // Assert — булеві умови та діапазони
        Assert.True(compound > simple);
        Assert.False(compound == simple);
        Assert.InRange(compound, 4_400m, 4_600m);
        Assert.NotInRange(compound, 0m, simple);
    }

    [Fact]
    public void CalculateInterest_NegativeAmount_ThrowsArgumentException()
    {
        // Act & Assert — перевірка винятків
        var ex = Assert.Throws<ArgumentException>(() => _calculator.CalculateInterest(-500m, 10m, 1));
        Assert.Equal("amount", ex.ParamName);
        Assert.Contains("більшою за нуль", ex.Message);
    }

    [Fact]
    public void FormatReport_ValidDeposit_ContainsAllParts()
    {
        // Act
        var report = _calculator.FormatReport(10_000m, 12.5m, 3);

        // Assert — перевірка рядків
        Assert.StartsWith("Депозит 10000.00 грн", report);
        Assert.Contains("відсотки 3750.00 грн", report);
        Assert.EndsWith("разом 13750.00 грн", report);
        Assert.Matches(@"під \d+(\.\d+)?% на \d+ р\.", report);
    }

    [Fact]
    public void GetStandardRates_CalledTwice_ReturnsSameCachedInstance()
    {
        // Act
        var first = _calculator.GetStandardRates();
        var second = new InterestCalculator().GetStandardRates();

        // Assert — перевірка посилань
        Assert.NotNull(first);
        Assert.Same(first, second);
        Assert.NotSame(_calculator, new InterestCalculator());
    }

    [Fact]
    public void FindStandardRate_UnknownProduct_ReturnsNull()
    {
        // Act
        var unknown = _calculator.FindStandardRate("Crypto");
        var premium = _calculator.FindStandardRate("premium");

        // Assert
        Assert.Null(unknown);
        Assert.NotNull(premium);
        Assert.Equal(16.0m, premium);
    }

    // ---------- [Theory] + [InlineData]: дані безпосередньо в атрибуті ----------

    [Theory]
    [InlineData(1_000, 10, 1, 100)]
    [InlineData(5_000, 8, 2, 800)]
    [InlineData(20_000, 15.5, 5, 15_500)]
    [InlineData(1_000, 0, 10, 0)]        // гранична ставка 0%
    [InlineData(1_000, 100, 1, 1_000)]   // гранична ставка 100%
    [InlineData(1_000, 10, 0, 0)]        // граничний строк 0 років
    public void CalculateInterest_VariousInputs_ReturnsExpected(double amount, double rate, int years, double expected)
    {
        var result = _calculator.CalculateInterest((decimal)amount, (decimal)rate, years);
        Assert.Equal((decimal)expected, result);
    }

    [Theory]
    [InlineData(0, 10, 1)]
    [InlineData(1_000, -1, 1)]
    [InlineData(1_000, 100.01, 1)]
    [InlineData(1_000, 10, -1)]
    [InlineData(1_000, 10, 101)]
    public void CalculateInterest_InvalidArguments_ThrowsArgumentException(double amount, double rate, int years)
    {
        Assert.Throws<ArgumentException>(() => _calculator.CalculateInterest((decimal)amount, (decimal)rate, years));
    }

    // ---------- [Theory] + [MemberData]: дані зі статичної властивості ----------

    public static IEnumerable<object[]> YearsToTargetData =>
        new List<object[]>
        {
            new object[] { 10_000m, 14m, 20_000m, 6 },   // подвоєння під 14%
            new object[] { 10_000m, 10m, 11_000m, 1 },
            new object[] { 10_000m, 5m, 10_000m, 0 },    // ціль уже досягнута
            new object[] { 1_000m, 100m, 8_000m, 3 }
        };

    [Theory]
    [MemberData(nameof(YearsToTargetData))]
    public void YearsToReachTarget_ValidData_ReturnsYears(decimal amount, decimal rate, decimal target, int expectedYears)
    {
        var years = _calculator.YearsToReachTarget(amount, rate, target);
        Assert.Equal(expectedYears, years);
    }

    // ---------- [Theory] + [ClassData]: дані з окремого класу ----------

    [Theory]
    [ClassData(typeof(CompoundInterestTestData))]
    public void CalculateCompoundInterest_KnownValues_ReturnsExpected(
        decimal amount, decimal rate, int years, int periods, decimal expected)
    {
        var interest = _calculator.CalculateCompoundInterest(amount, rate, years, periods);
        Assert.Equal(expected, interest);
    }

    [Fact]
    public void CalculateCompoundInterest_InvalidPeriods_ThrowsArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() => _calculator.CalculateCompoundInterest(1_000m, 10m, 1, 0));
        Assert.Equal("periodsPerYear", ex.ParamName);
    }

    [Fact]
    public void YearsToReachTarget_ZeroRate_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => _calculator.YearsToReachTarget(1_000m, 0m, 2_000m));
    }

    [Theory]
    [InlineData(false, 11_250)]
    [InlineData(true, 11_324.16)]
    public void GetTotalAmount_SimpleOrCompound_ReturnsBalance(bool compound, double expected)
    {
        var total = _calculator.GetTotalAmount(10_000m, 12.5m, 1, compound);
        Assert.Equal((decimal)expected, total);
    }
}

/// <summary>Набір даних для [ClassData]: клас, що реалізує IEnumerable&lt;object[]&gt;.</summary>
public class CompoundInterestTestData : IEnumerable<object[]>
{
    public IEnumerator<object[]> GetEnumerator()
    {
        yield return new object[] { 1_000m, 10m, 1, 1, 100.00m };    // щорічна капіталізація = прості відсотки
        yield return new object[] { 1_000m, 10m, 2, 1, 210.00m };    // 1000·1.1² − 1000
        yield return new object[] { 10_000m, 12m, 1, 12, 1_268.25m }; // щомісячна капіталізація
        yield return new object[] { 5_000m, 0m, 3, 4, 0.00m };        // нульова ставка
    }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
