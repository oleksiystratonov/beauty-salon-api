using BeautySalon.Api.Common;
using BeautySalon.Api.Dtos;
using BeautySalon.Api.Models;
using BeautySalon.Api.Repositories;
using BeautySalon.Api.Services;
using Moq;

namespace BeautySalon.UnitTests;

/// <summary>Unit-тести бізнес-задачі 1 «Онлайн-запис на послугу до майстра» з mock-репозиторіями.</summary>
public class AppointmentServiceTests
{
    private readonly Mock<IAppointmentRepository> _appointments = new();
    private readonly Mock<IClientRepository> _clients = new();
    private readonly Mock<IStylistRepository> _stylists = new();
    private readonly Mock<ISalonServiceRepository> _services = new();
    private readonly AppointmentService _service;

    private readonly Stylist _stylist = TestData.Stylist();
    private readonly SalonService _coloring = TestData.Coloring();

    public AppointmentServiceTests()
    {
        _clients.Setup(r => r.GetByIdAsync(It.IsAny<string>())).ReturnsAsync(TestData.Client());
        _stylists.Setup(r => r.GetByIdAsync(_stylist.Id!)).ReturnsAsync(_stylist);
        _services.Setup(r => r.GetByIdAsync(_coloring.Id!)).ReturnsAsync(_coloring);
        _appointments.Setup(r => r.GetActiveByStylistAsync(It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                     .ReturnsAsync(new List<AppointmentVisit>());

        _service = new AppointmentService(_appointments.Object, _clients.Object, _stylists.Object, _services.Object,
            TestData.CreateMapper(), new FixedTimeProvider(TestData.Now));
    }

    private BookAppointmentDto Request(int hour = 10, decimal deposit = 480m) => new()
    {
        ClientId = "6650aa00aa00aa00aa00c001", StylistId = _stylist.Id!, ServiceId = _coloring.Id!,
        StartTime = TestData.Now.Date.AddHours(hour), DepositAmount = deposit
    };

    [Fact]
    public async Task BookAppointmentAsync_FreeSlot_CreatesBookedVisitWithServiceDuration()
    {
        // Act
        var result = await _service.BookAppointmentAsync(Request());

        // Assert
        Assert.Equal(VisitStatus.Booked, result.Status);
        Assert.Equal(TimeSpan.FromMinutes(90), result.EndTime - result.StartTime);
        Assert.Equal(2400m, result.BasePrice);
        Assert.Equal("Складне фарбування", result.ServiceName);
        _appointments.Verify(r => r.CreateAsync(It.Is<AppointmentVisit>(v =>
            v.Status == VisitStatus.Booked && v.DepositAmount == 480m)), Times.Once);
    }

    [Theory]
    [InlineData(479.99)]
    [InlineData(0.01)]
    public async Task BookAppointmentAsync_DepositBelow20Percent_ThrowsBusinessRule(double deposit)
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.BookAppointmentAsync(Request(deposit: (decimal)deposit)));
        Assert.Contains("20%", ex.Message);
        _appointments.Verify(r => r.CreateAsync(It.IsAny<AppointmentVisit>()), Times.Never);
    }

    [Fact]
    public async Task BookAppointmentAsync_SlotTaken_ThrowsBusinessRule()
    {
        _appointments.Setup(r => r.GetActiveByStylistAsync(_stylist.Id!, It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                     .ReturnsAsync(new List<AppointmentVisit> { TestData.Visit(VisitStatus.Booked) });

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.BookAppointmentAsync(Request()));
        Assert.Contains("зайнятий", ex.Message);
    }

    [Theory]
    [InlineData(8)]    // до початку робочого дня
    [InlineData(19)]   // 19:00 + 90 хв виходить за 20:00
    public async Task BookAppointmentAsync_OutsideWorkingHours_ThrowsBusinessRule(int hour)
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.BookAppointmentAsync(Request(hour)));
    }

    [Fact]
    public async Task BookAppointmentAsync_StylistDayOff_ThrowsBusinessRule()
    {
        _stylist.DaysOff.Add(TestData.Now.Date);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.BookAppointmentAsync(Request()));
        Assert.Contains("IsWorkingDay == false", ex.Message);
    }

    [Fact]
    public async Task BookAppointmentAsync_ServiceNotProvidedByStylist_ThrowsBusinessRule()
    {
        _stylist.ServiceIds.Remove(_coloring.Id!);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.BookAppointmentAsync(Request()));
    }

    [Fact]
    public async Task BookAppointmentAsync_UnknownStylist_ThrowsNotFound()
    {
        var dto = Request();
        dto.StylistId = "6650aa00aa00aa00aa00ffff";

        await Assert.ThrowsAsync<NotFoundException>(() => _service.BookAppointmentAsync(dto));
        _services.Verify(r => r.GetByIdAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task BookAppointmentAsync_PastTime_ThrowsBadRequest()
    {
        var dto = Request();
        dto.StartTime = TestData.Now.AddHours(-1);

        await Assert.ThrowsAsync<BadRequestException>(() => _service.BookAppointmentAsync(dto));
    }
}
