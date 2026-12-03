using BeautySalon.Api.Common;

namespace BeautySalon.Api.Services.Commands;

/// <summary>Запис журналу виконаних команд.</summary>
public record CommandHistoryEntry(int Number, string Name, string Description, string User, DateTime ExecutedAt,
                                  DateTime? UndoneAt);

/// <summary>
/// Invoker патерну Command: виконує команди, веде історію і підтримує Undo / Redo.
/// Зареєстрований як Singleton, тому історія спільна для всіх запитів адміністраторів.
/// Отримувачів (репозиторії) команди беруть із контейнера запиту, що викликав Invoker.
/// </summary>
public class AdminCommandInvoker(TimeProvider clock)
{
    private sealed class Item(int number, IAdminCommand command, string user, DateTime at)
    {
        public int Number { get; } = number;
        public IAdminCommand Command { get; } = command;
        public string User { get; } = user;
        public DateTime ExecutedAt { get; set; } = at;
        public DateTime? UndoneAt { get; set; }
    }

    private readonly SemaphoreSlim _lock = new(1, 1);   // команди виконуються строго послідовно
    private readonly List<Item> _done = new();           // стек виконаних (для Undo)
    private readonly Stack<Item> _undone = new();        // стек скасованих (для Redo)
    private readonly List<Item> _journal = new();        // повний журнал
    private int _counter;

    public async Task<CommandHistoryEntry> ExecuteAsync(IAdminCommand command, IServiceProvider services, string user)
    {
        await _lock.WaitAsync();
        try
        {
            await command.ExecuteAsync(services);     // якщо команда кинула виняток — в історію вона не потрапляє
            var item = new Item(++_counter, command, user, clock.GetUtcNow().UtcDateTime);
            _done.Add(item);
            _journal.Add(item);
            _undone.Clear();                           // нова дія робить Redo неможливим
            return ToEntry(item);
        }
        finally { _lock.Release(); }
    }

    public async Task<CommandHistoryEntry> UndoAsync(IServiceProvider services)
    {
        await _lock.WaitAsync();
        try
        {
            if (_done.Count == 0) throw new BusinessRuleException("Немає дій для скасування");
            var item = _done[^1];
            await item.Command.UndoAsync(services);
            _done.RemoveAt(_done.Count - 1);
            item.UndoneAt = clock.GetUtcNow().UtcDateTime;
            _undone.Push(item);
            return ToEntry(item);
        }
        finally { _lock.Release(); }
    }

    public async Task<CommandHistoryEntry> RedoAsync(IServiceProvider services)
    {
        await _lock.WaitAsync();
        try
        {
            if (_undone.Count == 0) throw new BusinessRuleException("Немає скасованих дій для повторення");
            var item = _undone.Peek();
            await item.Command.ExecuteAsync(services);   // та сама команда виконується повторно
            _undone.Pop();
            item.UndoneAt = null;
            item.ExecutedAt = clock.GetUtcNow().UtcDateTime;
            _done.Add(item);
            return ToEntry(item);
        }
        finally { _lock.Release(); }
    }

    public IReadOnlyList<CommandHistoryEntry> History()
    {
        lock (_journal) return _journal.Select(ToEntry).Reverse().ToList();
    }

    private static CommandHistoryEntry ToEntry(Item i) =>
        new(i.Number, i.Command.Name, i.Command.Description, i.User, i.ExecutedAt, i.UndoneAt);
}
