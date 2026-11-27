using System.Collections.Concurrent;

namespace BookHub.Singleton;

/// <summary>
/// Singleton: єдиний міський реєстр «Книжкового хабу» — спільний каталог книг усіх місцевих бібліотек.
/// Гарантує один екземпляр (приватний конструктор) і глобальну точку доступу (Instance).
/// Ледача потокобезпечна ініціалізація через Lazy&lt;T&gt;.
/// </summary>
public sealed class BookHubRegistry
{
    private static readonly Lazy<BookHubRegistry> LazyInstance =
        new(() => new BookHubRegistry(), LazyThreadSafetyMode.ExecutionAndPublication);

    private readonly ConcurrentDictionary<string, BookRecord> _books = new();
    private readonly ConcurrentDictionary<string, Library> _libraries = new();
    private int _operations;

    public static BookHubRegistry Instance => LazyInstance.Value;

    /// <summary>Момент створення екземпляра — доводить, що конструктор викликано один раз.</summary>
    public DateTime CreatedAt { get; }

    public static int ConstructorCalls { get; private set; }

    private BookHubRegistry()
    {
        ConstructorCalls++;
        CreatedAt = DateTime.Now;
    }

    public void RegisterLibrary(string code, string name, string district) =>
        _libraries.TryAdd(code, new Library(code, name, district));

    public BookRecord RegisterBook(string isbn, string title, string author, string libraryCode)
    {
        if (!_libraries.ContainsKey(libraryCode))
            throw new InvalidOperationException($"Бібліотеку {libraryCode} не зареєстровано в хабі");

        Interlocked.Increment(ref _operations);
        return _books.AddOrUpdate(isbn,
            _ => new BookRecord(isbn, title, author) { Copies = { [libraryCode] = 1 } },
            (_, existing) =>
            {
                lock (existing)
                {
                    existing.Copies[libraryCode] = existing.Copies.GetValueOrDefault(libraryCode) + 1;
                }
                return existing;
            });
    }

    /// <summary>Пошук книги в усіх бібліотеках хабу.</summary>
    public IReadOnlyList<(Library Library, int Available)> FindAvailable(string isbn)
    {
        if (!_books.TryGetValue(isbn, out var book)) return Array.Empty<(Library, int)>();
        lock (book)
        {
            return book.Copies.Where(c => c.Value > 0)
                       .Select(c => (_libraries[c.Key], c.Value))
                       .OrderByDescending(x => x.Value)
                       .ToList();
        }
    }

    /// <summary>Видача примірника з бібліотеки, де він є в наявності.</summary>
    public string Lend(string isbn, string readerName)
    {
        var options = FindAvailable(isbn);
        if (options.Count == 0)
            return $"Книга {isbn} відсутня в усіх бібліотеках хабу — читача {readerName} додано в чергу";

        var (library, _) = options[0];
        var book = _books[isbn];
        lock (book) { book.Copies[library.Code]--; }
        Interlocked.Increment(ref _operations);
        return $"«{book.Title}» видано читачу {readerName} у бібліотеці «{library.Name}» ({library.District})";
    }

    public string GetStatistics() =>
        $"Бібліотек: {_libraries.Count}, назв книг: {_books.Count}, " +
        $"примірників: {_books.Values.Sum(b => b.Copies.Values.Sum())}, операцій: {_operations}";
}

public record Library(string Code, string Name, string District);

public class BookRecord(string isbn, string title, string author)
{
    public string Isbn { get; } = isbn;
    public string Title { get; } = title;
    public string Author { get; } = author;
    public Dictionary<string, int> Copies { get; } = new();
}
