using BeautySalon.Api.Common;
using BeautySalon.Api.Models;
using BeautySalon.Api.Repositories;
using BeautySalon.Api.Services.Commands;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace BeautySalon.UnitTests;

/// <summary>ЛР9: перевірка патерну Command — виконання, скасування, повторення та журнал.</summary>
public class AdminCommandTests
{
    // проста in-memory реалізація репозиторію послуг
    private sealed class FakeServiceRepo : ISalonServiceRepository
    {
        public readonly Dictionary<string, SalonService> Items = new();
        public Task<List<SalonService>> GetAllAsync() => Task.FromResult(Items.Values.ToList());
        public Task<SalonService?> GetByIdAsync(string id) => Task.FromResult(Items.GetValueOrDefault(id));
        public Task<List<SalonService>> GetByIdsAsync(IEnumerable<string> ids) =>
            Task.FromResult(ids.Where(Items.ContainsKey).Select(i => Items[i]).ToList());
        public Task CreateAsync(SalonService e) { Items[e.Id!] = e; return Task.CompletedTask; }
        public Task<bool> UpdateAsync(SalonService e) { Items[e.Id!] = e; return Task.FromResult(true); }
        public Task<bool> DeleteAsync(string id) => Task.FromResult(Items.Remove(id));
    }

    private static (IServiceProvider sp, FakeServiceRepo repo) Setup()
    {
        var repo = new FakeServiceRepo();
        repo.Items["s1"] = new SalonService { Id = "s1", Name = "Жіноча стрижка", Category = ServiceCategory.Hair, Price = 650m };
        repo.Items["s2"] = new SalonService { Id = "s2", Name = "Складне фарбування", Category = ServiceCategory.Hair, Price = 2400m };
        repo.Items["s3"] = new SalonService { Id = "s3", Name = "Манікюр", Category = ServiceCategory.Nails, Price = 550m };
        var sp = new ServiceCollection().AddSingleton<ISalonServiceRepository>(repo).BuildServiceProvider();
        return (sp, repo);
    }

    [Fact]
    public async Task ChangePrice_ExecuteThenUndo_RestoresOldPrice()
    {
        var (sp, repo) = Setup();
        var cmd = new ChangeServicePriceCommand("s1", 700m);

        await cmd.ExecuteAsync(sp);
        Assert.Equal(700m, repo.Items["s1"].Price);
        Assert.Equal("«Жіноча стрижка»: 650 → 700 грн", cmd.Description);

        await cmd.UndoAsync(sp);
        Assert.Equal(650m, repo.Items["s1"].Price);
    }

    [Fact]
    public async Task CategoryMacro_ChangesOnlyCategory_AndUndoRestoresAll()
    {
        var (sp, repo) = Setup();
        var cmd = new CategoryPriceChangeCommand(ServiceCategory.Hair, -10m);

        await cmd.ExecuteAsync(sp);
        Assert.Equal(585m, repo.Items["s1"].Price);
        Assert.Equal(2160m, repo.Items["s2"].Price);
        Assert.Equal(550m, repo.Items["s3"].Price);      // інша категорія не змінилася

        await cmd.UndoAsync(sp);
        Assert.Equal(650m, repo.Items["s1"].Price);
        Assert.Equal(2400m, repo.Items["s2"].Price);
    }

    [Fact]
    public async Task Invoker_UndoRedo_AndNewCommandClearsRedo()
    {
        var (sp, repo) = Setup();
        var invoker = new AdminCommandInvoker(TimeProvider.System);

        await invoker.ExecuteAsync(new ChangeServicePriceCommand("s3", 600m), sp, "admin@salon.ua");
        await invoker.ExecuteAsync(new ChangeServicePriceCommand("s3", 620m), sp, "admin@salon.ua");

        await invoker.UndoAsync(sp);
        Assert.Equal(600m, repo.Items["s3"].Price);
        await invoker.RedoAsync(sp);
        Assert.Equal(620m, repo.Items["s3"].Price);

        await invoker.UndoAsync(sp);
        await invoker.ExecuteAsync(new ChangeServicePriceCommand("s1", 680m), sp, "admin@salon.ua");
        await Assert.ThrowsAsync<BusinessRuleException>(() => invoker.RedoAsync(sp));   // гілку Redo втрачено
        Assert.Equal(3, invoker.History().Count);
    }

    [Fact]
    public async Task Invoker_FailedCommand_IsNotRecorded()
    {
        var (sp, _) = Setup();
        var invoker = new AdminCommandInvoker(TimeProvider.System);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            invoker.ExecuteAsync(new ChangeServicePriceCommand("missing", 100m), sp, "admin@salon.ua"));
        await Assert.ThrowsAsync<BadRequestException>(() =>
            invoker.ExecuteAsync(new ChangeServicePriceCommand("s1", -5m), sp, "admin@salon.ua"));

        Assert.Empty(invoker.History());
        await Assert.ThrowsAsync<BusinessRuleException>(() => invoker.UndoAsync(sp));
    }

    [Fact]
    public async Task DayOff_WithBookedVisit_IsRejected()
    {
        var day = new DateTime(2026, 12, 15);
        var stylist = new Stylist { Id = "st1", FullName = "Олена Коваль" };
        var stylists = new Mock<IStylistRepository>();
        stylists.Setup(r => r.GetByIdAsync("st1")).ReturnsAsync(stylist);
        var visits = new Mock<IAppointmentRepository>();
        visits.Setup(r => r.GetActiveByStylistAsync("st1", day, day.AddDays(1)))
              .ReturnsAsync(new List<AppointmentVisit> { new() { StylistId = "st1", Status = VisitStatus.Booked } });
        var sp = new ServiceCollection().AddSingleton(stylists.Object).AddSingleton(visits.Object).BuildServiceProvider();

        await Assert.ThrowsAsync<BusinessRuleException>(() => new StylistDayOffCommand("st1", day).ExecuteAsync(sp));
        Assert.Empty(stylist.DaysOff);
        stylists.Verify(r => r.UpdateAsync(It.IsAny<Stylist>()), Times.Never);
    }
}
