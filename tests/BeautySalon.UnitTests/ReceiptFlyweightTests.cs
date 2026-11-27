using BeautySalon.Api.Common;
using BeautySalon.Api.Models;
using BeautySalon.Api.Repositories;
using BeautySalon.Api.Services.Receipts;
using Moq;

namespace BeautySalon.UnitTests;

/// <summary>ЛР8: перевірка Flyweight — спільне використання типів рядків чека.</summary>
public class ReceiptFlyweightTests
{
    [Fact]
    public void Factory_SameIntrinsicState_ReturnsSameInstance()
    {
        var factory = new ReceiptLineTypeFactory();

        var a = factory.Get("Послуга", "Жіноча стрижка", "посл.", 650m);
        var b = factory.Get("Послуга", "Жіноча стрижка", "посл.", 650m);
        var c = factory.Get("Послуга", "Жіноча стрижка", "посл.", 700m);

        Assert.Same(a, b);
        Assert.NotSame(a, c);
        Assert.Equal(2, factory.PoolSize);
        Assert.Equal(3, factory.Requests);
    }

    [Fact]
    public void LineType_Render_UsesExtrinsicState()
    {
        var type = new ReceiptLineTypeFactory().Get("Матеріал", "Масажна олія", "мл", 2m);

        Assert.Equal(60m, type.Amount(30, 0m));
        Assert.Contains("30 мл", type.Render(30, 0m));
        Assert.Equal(50m, type.Amount(30, 10m));
    }

    [Fact]
    public async Task BuildAllReceipts_ManyVisits_SharesLineTypes()
    {
        var visits = Enumerable.Range(0, 50).Select(i =>
        {
            var v = TestData.Visit(VisitStatus.Completed);
            v.Id = $"6650aa00aa00aa00aa00{i:d4}";
            v.UsedMaterials.Add(new UsedMaterial { Name = "Фарба", Quantity = 60, Unit = "мл" });
            return v;
        }).ToList();
        var repo = new Mock<IAppointmentRepository>();
        repo.Setup(r => r.GetAllAsync()).ReturnsAsync(visits);
        var factory = new ReceiptLineTypeFactory();
        var service = new ReceiptService(repo.Object, factory);

        var receipts = await service.BuildAllReceiptsAsync();

        Assert.Equal(50, receipts.Count);
        Assert.Equal(150, factory.Requests);   // 3 рядки × 50 чеків
        Assert.Equal(3, factory.PoolSize);     // але лише 3 спільні легковаговики
        Assert.Equal(147, service.GetStats().ObjectsSaved);
    }

    [Fact]
    public async Task BuildReceipt_BookedVisit_ThrowsBusinessRule()
    {
        var repo = new Mock<IAppointmentRepository>();
        repo.Setup(r => r.GetByIdAsync(It.IsAny<string>())).ReturnsAsync(TestData.Visit(VisitStatus.Booked));

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            new ReceiptService(repo.Object, new ReceiptLineTypeFactory()).BuildReceiptAsync("6650aa00aa00aa00aa00d001"));
    }
}
