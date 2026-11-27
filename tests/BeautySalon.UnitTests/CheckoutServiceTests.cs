using BeautySalon.Api.Common;
using BeautySalon.Api.Dtos;
using BeautySalon.Api.Models;
using BeautySalon.Api.Repositories;
using BeautySalon.Api.Services;
using BeautySalon.Api.Services.Pricing;
using Moq;

namespace BeautySalon.UnitTests;

/// <summary>
/// Unit-тести CheckoutService (бізнес-задача 3 + LINQ-звіти).
/// Репозиторії замінено mock-об'єктами Moq — сервіс ізольований від MongoDB.
/// </summary>
public class CheckoutServiceTests
{
    private readonly Mock<IAppointmentRepository> _appointments = new();
    private readonly Mock<IClientRepository> _clients = new();
    private readonly Mock<IStylistRepository> _stylists = new();
    private readonly FixedTimeProvider _clock = new(TestData.Now);
    private readonly CheckoutService _service;

    public CheckoutServiceTests()
    {
        _service = new CheckoutService(_appointments.Object, _clients.Object, _stylists.Object,
            new PricingCreatorSelector(), _clock);
    }

    // ---------- CheckoutAsync ----------

    [Fact]
    public async Task CheckoutAsync_VipClient_AppliesDiscountsDepositAndCashback()
    {
        // Arrange
        var visit = TestData.Visit(VisitStatus.ServiceFinished);
        var client = TestData.Client(vip: true);
        _appointments.Setup(r => r.GetByIdAsync(visit.Id!)).ReturnsAsync(visit);
        _clients.Setup(r => r.GetByIdAsync(client.Id!)).ReturnsAsync(client);

        // Act
        var result = await _service.CheckoutAsync(visit.Id!, new CheckoutDto { HomeCosmeticsAmount = 600m });

        // Assert: 2650 − 10% + 600 − 5% = 2955; до сплати 2955 − 480 = 2475; кешбек 3% = 88.65
        Assert.Equal(2650m, result.ServicesTotal);
        Assert.Equal(265m, result.ServicesDiscount);
        Assert.Equal(30m, result.CosmeticsDiscount);
        Assert.Equal(2955m, result.TotalAmount);
        Assert.Equal(2475m, result.AmountToPay);
        Assert.Equal(88.65m, result.CashbackPoints);
        Assert.Equal(98.65m, result.ClientBonusBalance);
        Assert.Equal("VIP Client", result.PricingPolicy);
        Assert.Equal(VisitStatus.Completed, visit.Status);
        _appointments.Verify(r => r.UpdateAsync(It.Is<AppointmentVisit>(v => v.Status == VisitStatus.Completed)), Times.Once);
        _clients.Verify(r => r.UpdateAsync(It.Is<Client>(c => c.BonusPoints == 98.65m)), Times.Once);
    }

    [Fact]
    public async Task CheckoutAsync_RegularClient_NoDiscountOnlyDepositDeducted()
    {
        // Arrange
        var visit = TestData.Visit(VisitStatus.ServiceFinished);
        _appointments.Setup(r => r.GetByIdAsync(visit.Id!)).ReturnsAsync(visit);
        _clients.Setup(r => r.GetByIdAsync(It.IsAny<string>())).ReturnsAsync(TestData.Client(vip: false));

        // Act
        var result = await _service.CheckoutAsync(visit.Id!, new CheckoutDto { HomeCosmeticsAmount = 0m });

        // Assert
        Assert.Equal(0m, result.ServicesDiscount + result.CosmeticsDiscount);
        Assert.Equal(2650m, result.TotalAmount);
        Assert.Equal(2170m, result.AmountToPay);
        Assert.Equal(79.5m, result.CashbackPoints);
    }

    [Fact]
    public async Task CheckoutAsync_DepositExceedsTotal_AmountToPayIsZero()
    {
        // Arrange — граничний випадок: аванс більший за чек
        var visit = TestData.Visit(VisitStatus.ServiceFinished, deposit: 5000m);
        _appointments.Setup(r => r.GetByIdAsync(visit.Id!)).ReturnsAsync(visit);
        _clients.Setup(r => r.GetByIdAsync(It.IsAny<string>())).ReturnsAsync(TestData.Client());

        // Act
        var result = await _service.CheckoutAsync(visit.Id!, new CheckoutDto());

        // Assert
        Assert.Equal(0m, result.AmountToPay);
    }

    [Theory]
    [InlineData(VisitStatus.Booked)]
    [InlineData(VisitStatus.InService)]
    [InlineData(VisitStatus.Completed)]
    [InlineData(VisitStatus.NoShow)]
    public async Task CheckoutAsync_VisitNotFinished_ThrowsBusinessRuleAndDoesNotSave(VisitStatus status)
    {
        // Arrange
        var visit = TestData.Visit(status);
        _appointments.Setup(r => r.GetByIdAsync(visit.Id!)).ReturnsAsync(visit);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CheckoutAsync(visit.Id!, new CheckoutDto()));
        Assert.Contains("ServiceFinished", ex.Message);
        _appointments.Verify(r => r.UpdateAsync(It.IsAny<AppointmentVisit>()), Times.Never);
        _clients.Verify(r => r.UpdateAsync(It.IsAny<Client>()), Times.Never);
    }

    [Fact]
    public async Task CheckoutAsync_UnknownVisit_ThrowsNotFound()
    {
        _appointments.Setup(r => r.GetByIdAsync(It.IsAny<string>())).ReturnsAsync((AppointmentVisit?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.CheckoutAsync("6650aa00aa00aa00aa00ffff", new CheckoutDto()));
        _clients.Verify(r => r.GetByIdAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task CheckoutAsync_NegativeCosmetics_ThrowsBadRequestBeforeLoading()
    {
        await Assert.ThrowsAsync<BadRequestException>(() =>
            _service.CheckoutAsync("6650aa00aa00aa00aa00d001", new CheckoutDto { HomeCosmeticsAmount = -1m }));
        _appointments.Verify(r => r.GetByIdAsync(It.IsAny<string>()), Times.Never);
    }

    // ---------- MarkNoShowAsync ----------

    [Fact]
    public async Task MarkNoShowAsync_TimePassed_DepositGoesToStylist()
    {
        // Arrange
        var visit = TestData.Visit(VisitStatus.Booked);
        var stylist = TestData.Stylist();
        _clock.Now = visit.StartTime.AddMinutes(20);
        _appointments.Setup(r => r.GetByIdAsync(visit.Id!)).ReturnsAsync(visit);
        _stylists.Setup(r => r.GetByIdAsync(visit.StylistId)).ReturnsAsync(stylist);

        // Act
        var result = await _service.MarkNoShowAsync(visit.Id!);

        // Assert
        Assert.Equal(VisitStatus.NoShow, result.Status);
        Assert.Equal(480m, result.RetainedDeposit);
        Assert.Equal(480m, stylist.PenaltyEarnings);
        _stylists.Verify(r => r.UpdateAsync(stylist), Times.Once);
        _appointments.Verify(r => r.UpdateAsync(visit), Times.Once);
    }

    [Fact]
    public async Task MarkNoShowAsync_BeforeStartTime_ThrowsBusinessRule()
    {
        var visit = TestData.Visit(VisitStatus.Booked);
        _appointments.Setup(r => r.GetByIdAsync(visit.Id!)).ReturnsAsync(visit);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.MarkNoShowAsync(visit.Id!));
        _stylists.Verify(r => r.UpdateAsync(It.IsAny<Stylist>()), Times.Never);
    }

    // ---------- GetRevenueSummaryAsync (LINQ) ----------

    [Fact]
    public async Task GetRevenueSummaryAsync_MixedVisits_AggregatesCorrectly()
    {
        // Arrange
        const string a = "6650aa00aa00aa00aa00a001", b = "6650aa00aa00aa00aa00a002";
        _appointments.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<AppointmentVisit>
        {
            TestData.Closed(a, VisitStatus.Completed, 1000m),
            TestData.Closed(a, VisitStatus.Completed, 3000m),
            TestData.Closed(b, VisitStatus.Completed, 2000m),
            TestData.Closed(b, VisitStatus.NoShow, 0m, deposit: 110m),
            TestData.Closed(b, VisitStatus.Booked, 0m),
            TestData.Closed(a, VisitStatus.Completed, 9999m, dayOffset: 40) // поза періодом
        });

        // Act
        var summary = await _service.GetRevenueSummaryAsync(TestData.Now.AddDays(-1), TestData.Now.AddDays(30));

        // Assert
        Assert.Equal(3, summary.CompletedVisits);
        Assert.Equal(6000m, summary.TotalRevenue);
        Assert.Equal(2000m, summary.AverageCheck);
        Assert.Equal(3000m, summary.MaxCheck);
        Assert.Equal(180m, summary.TotalCashback);
        Assert.Equal(1, summary.NoShowCount);
        Assert.Equal(110m, summary.RetainedDeposits);
        Assert.Equal(25m, summary.NoShowRatePercent);
        _appointments.Verify(r => r.GetAllAsync(), Times.Once);
    }

    [Fact]
    public async Task GetRevenueSummaryAsync_EmptyCollection_ReturnsZeros()
    {
        _appointments.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<AppointmentVisit>());

        var summary = await _service.GetRevenueSummaryAsync(TestData.Now, TestData.Now.AddDays(7));

        Assert.Equal(0, summary.CompletedVisits);
        Assert.Equal(0m, summary.TotalRevenue);
        Assert.Equal(0m, summary.AverageCheck);
        Assert.Equal(0m, summary.NoShowRatePercent);
    }

    [Theory]
    [InlineData(0, 0)]      // порожній період
    [InlineData(5, 1)]      // початок пізніше за кінець
    [InlineData(0, 400)]    // більше за рік
    public async Task GetRevenueSummaryAsync_InvalidPeriod_ThrowsBadRequest(int fromDays, int toDays)
    {
        await Assert.ThrowsAsync<BadRequestException>(() =>
            _service.GetRevenueSummaryAsync(TestData.Now.AddDays(fromDays), TestData.Now.AddDays(toDays)));
        _appointments.Verify(r => r.GetAllAsync(), Times.Never);
    }

    // ---------- GetTopStylistAsync (LINQ GroupBy) ----------

    [Fact]
    public async Task GetTopStylistAsync_SeveralStylists_ReturnsMaxRevenue()
    {
        const string a = "6650aa00aa00aa00aa00a001", b = "6650aa00aa00aa00aa00a002";
        _appointments.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<AppointmentVisit>
        {
            TestData.Closed(a, VisitStatus.Completed, 1500m),
            TestData.Closed(b, VisitStatus.Completed, 1200m),
            TestData.Closed(b, VisitStatus.Completed, 900m),
            TestData.Closed(a, VisitStatus.NoShow, 5000m)
        });
        _stylists.Setup(r => r.GetByIdAsync(b)).ReturnsAsync(new Stylist { Id = b, FullName = "Ірина Мельник" });

        var top = await _service.GetTopStylistAsync(TestData.Now.AddDays(-1), TestData.Now.AddDays(1));

        Assert.Equal(b, top.StylistId);
        Assert.Equal("Ірина Мельник", top.FullName);
        Assert.Equal(2100m, top.Revenue);
        Assert.Equal(2, top.CompletedVisits);
        _stylists.Verify(r => r.GetByIdAsync(a), Times.Never);
    }

    [Fact]
    public async Task GetTopStylistAsync_NoCompletedVisits_ThrowsNotFound()
    {
        _appointments.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<AppointmentVisit>
        {
            TestData.Closed("6650aa00aa00aa00aa00a001", VisitStatus.NoShow, 0m)
        });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.GetTopStylistAsync(TestData.Now.AddDays(-1), TestData.Now.AddDays(1)));
    }
}
