using BeautySalon.Api.Common;
using BeautySalon.Api.Models;
using BeautySalon.Api.Repositories;

namespace BeautySalon.Api.Services.Commands;

/// <summary>
/// ЛР9 (Command): адміністративна дія як об'єкт. Команда знає отримувача (репозиторій) і параметри,
/// запам'ятовує попередній стан під час виконання і вміє скасувати себе.
/// </summary>
public interface IAdminCommand
{
    /// <summary>Коротка назва типу команди.</summary>
    string Name { get; }

    /// <summary>Опис конкретної дії (заповнюється після виконання).</summary>
    string Description { get; }

    /// <summary>Виконати; репозиторії беруться з контейнера поточного HTTP-запиту.</summary>
    Task ExecuteAsync(IServiceProvider services);

    /// <summary>Повернути стан, що був до виконання.</summary>
    Task UndoAsync(IServiceProvider services);
}

/// <summary>ConcreteCommand: зміна ціни послуги прейскуранта.</summary>
public class ChangeServicePriceCommand(string serviceId, decimal newPrice) : IAdminCommand
{
    private decimal? _oldPrice;                 // стан для Undo
    private string _serviceName = "";

    public string Name => "Зміна ціни послуги";
    public string Description => $"«{_serviceName}»: {_oldPrice:0.##} → {newPrice:0.##} грн";

    public async Task ExecuteAsync(IServiceProvider services)
    {
        if (newPrice <= 0) throw new BadRequestException("Ціна має бути більшою за 0");
        var repo = services.GetRequiredService<ISalonServiceRepository>();
        var service = await repo.GetByIdAsync(serviceId)
                      ?? throw new NotFoundException($"Послугу {serviceId} не знайдено");
        _oldPrice = service.Price;
        _serviceName = service.Name;
        service.Price = newPrice;
        await repo.UpdateAsync(service);
    }

    public async Task UndoAsync(IServiceProvider services)
    {
        var repo = services.GetRequiredService<ISalonServiceRepository>();
        var service = await repo.GetByIdAsync(serviceId)
                      ?? throw new NotFoundException($"Послугу {serviceId} вже видалено — скасування неможливе");
        service.Price = _oldPrice!.Value;
        await repo.UpdateAsync(service);
    }
}

/// <summary>
/// Макрокоманда: знижка (або націнка) на всю категорію послуг. Складається з команд ChangeServicePriceCommand
/// і скасовує їх у зворотному порядку.
/// </summary>
public class CategoryPriceChangeCommand(ServiceCategory category, decimal percent) : IAdminCommand
{
    private readonly List<ChangeServicePriceCommand> _children = new();

    public string Name => percent < 0 ? "Знижка на категорію" : "Націнка на категорію";
    public string Description => $"{category}: {percent:+0.#;-0.#}% для {_children.Count} послуг";

    public async Task ExecuteAsync(IServiceProvider services)
    {
        if (percent is <= -90 or >= 200) throw new BadRequestException("Відсоток має бути в межах від −90 до +200");
        var repo = services.GetRequiredService<ISalonServiceRepository>();
        var inCategory = (await repo.GetAllAsync()).Where(s => s.Category == category).ToList();
        if (inCategory.Count == 0) throw new NotFoundException($"У категорії {category} немає послуг");
        _children.Clear();                       // при повторному виконанні (Redo) склад команди формується заново
        foreach (var s in inCategory)
        {
            var price = Math.Round(s.Price * (1 + percent / 100m), 0);    // округлення до гривні
            var child = new ChangeServicePriceCommand(s.Id!, price);
            await child.ExecuteAsync(services);
            _children.Add(child);
        }
    }

    public async Task UndoAsync(IServiceProvider services)
    {
        for (int i = _children.Count - 1; i >= 0; i--) await _children[i].UndoAsync(services);
    }
}

/// <summary>ConcreteCommand: вихідний день майстра (лікарняний, відпустка).</summary>
public class StylistDayOffCommand(string stylistId, DateTime date) : IAdminCommand
{
    private string _stylistName = "";

    public string Name => "Вихідний майстра";
    public string Description => $"{_stylistName}: {date:dd.MM.yyyy}";

    public async Task ExecuteAsync(IServiceProvider services)
    {
        var stylists = services.GetRequiredService<IStylistRepository>();
        var stylist = await stylists.GetByIdAsync(stylistId)
                      ?? throw new NotFoundException($"Майстра {stylistId} не знайдено");
        if (stylist.DaysOff.Any(d => d.Date == date.Date))
            throw new BusinessRuleException($"{date:dd.MM.yyyy} вже є вихідним днем майстра");

        // не можна поставити вихідний, якщо на цей день уже є записи клієнтів
        var visits = await services.GetRequiredService<IAppointmentRepository>()
            .GetActiveByStylistAsync(stylistId, date.Date, date.Date.AddDays(1));
        if (visits.Any(v => v.Status == VisitStatus.Booked))
            throw new BusinessRuleException($"На {date:dd.MM.yyyy} у майстра є записи клієнтів ({visits.Count})");

        _stylistName = stylist.FullName;
        stylist.DaysOff.Add(date.Date);
        await stylists.UpdateAsync(stylist);
    }

    public async Task UndoAsync(IServiceProvider services)
    {
        var stylists = services.GetRequiredService<IStylistRepository>();
        var stylist = await stylists.GetByIdAsync(stylistId)
                      ?? throw new NotFoundException($"Майстра {stylistId} вже видалено — скасування неможливе");
        stylist.DaysOff.RemoveAll(d => d.Date == date.Date);
        await stylists.UpdateAsync(stylist);
    }
}
