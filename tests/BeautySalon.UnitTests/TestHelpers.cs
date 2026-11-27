using AutoMapper;
using BeautySalon.Api.Mapping;
using BeautySalon.Api.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace BeautySalon.UnitTests;

/// <summary>Керований годинник: тести не залежать від реального часу.</summary>
public class FixedTimeProvider(DateTime utcNow) : TimeProvider
{
    public DateTime Now { get; set; } = utcNow;
    public override DateTimeOffset GetUtcNow() => new(Now, TimeSpan.Zero);
}

public static class TestData
{
    public static readonly DateTime Now = new(2026, 12, 1, 6, 0, 0, DateTimeKind.Utc); // вівторок, 06:00 UTC

    public static IMapper CreateMapper() =>
        new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>(), NullLoggerFactory.Instance).CreateMapper();

    public static Client Client(bool vip = false) => new()
    {
        Id = "6650aa00aa00aa00aa00c001", FullName = "Марія Петренко", Phone = "+380661234567",
        Email = "maria@example.com", HasVipCard = vip, BonusPoints = 10m
    };

    public static Stylist Stylist() => new()
    {
        Id = "6650aa00aa00aa00aa00a001", FullName = "Олена Коваль", Rating = 4.9,
        ServiceIds = { "6650aa00aa00aa00aa00b001", "6650aa00aa00aa00aa00b002" },
        WorkingDays = { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday },
        WorkStartHour = 9, WorkEndHour = 20
    };

    public static SalonService Coloring() => new()
    {
        Id = "6650aa00aa00aa00aa00b001", Name = "Складне фарбування", Category = ServiceCategory.Hair,
        Price = 2400m, DurationMinutes = 90
    };

    public static AppointmentVisit Visit(VisitStatus status, decimal deposit = 480m) => new()
    {
        Id = "6650aa00aa00aa00aa00d001", ClientId = "6650aa00aa00aa00aa00c001", StylistId = "6650aa00aa00aa00aa00a001",
        ServiceId = "6650aa00aa00aa00aa00b001", ServiceName = "Складне фарбування",
        StartTime = Now.AddHours(2), EndTime = Now.AddHours(3.5), BasePrice = 2400m, DepositAmount = deposit,
        Status = status,
        ExtraServices = { new VisitServiceLine { ServiceId = "6650aa00aa00aa00aa00b009", Name = "Доглядова маска", Price = 250m } }
    };

    public static AppointmentVisit Closed(string stylistId, VisitStatus status, decimal total, decimal deposit = 100m,
        int dayOffset = 0) => new()
    {
        Id = Guid.NewGuid().ToString("N")[..24], StylistId = stylistId, Status = status, TotalAmount = total,
        DepositAmount = deposit, DiscountAmount = total * 0.05m, CashbackPoints = total * 0.03m,
        StartTime = Now.AddDays(dayOffset)
    };
}
