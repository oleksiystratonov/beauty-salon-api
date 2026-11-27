using BookHub.Singleton;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine("=== ЛР7, Завдання 1. Singleton — реєстр «Книжкового хабу» ===\n");

// Різні клієнти системи отримують доступ до реєстру лише через BookHubRegistry.Instance
var librarianDesk = new LibrarianDesk("Бібліотекар центральної бібліотеки");
var readerKiosk = new ReaderKiosk("Кіоск самообслуговування, ТРЦ «Дафі»");

librarianDesk.Setup();
Console.WriteLine(readerKiosk.Search("978-617-12-0001-1"));
Console.WriteLine(readerKiosk.Borrow("978-617-12-0001-1", "Іван Мороз"));
Console.WriteLine(readerKiosk.Borrow("978-617-12-0001-1", "Анна Лисенко"));
Console.WriteLine(readerKiosk.Borrow("978-617-12-0001-1", "Петро Гнатюк"));
Console.WriteLine();

// Перевірка єдиності екземпляра
var a = BookHubRegistry.Instance;
var b = BookHubRegistry.Instance;
Console.WriteLine($"ReferenceEquals(a, b): {ReferenceEquals(a, b)}");
Console.WriteLine($"HashCode a = {a.GetHashCode()}, b = {b.GetHashCode()}");
Console.WriteLine($"Екземпляр створено: {a.CreatedAt:HH:mm:ss.fff}");

// Потокобезпечність: 8 потоків одночасно звертаються до Instance та реєструють книги
var hashes = new System.Collections.Concurrent.ConcurrentBag<int>();
Parallel.For(0, 8, i =>
{
    var registry = BookHubRegistry.Instance;
    hashes.Add(registry.GetHashCode());
    registry.RegisterBook("978-966-03-0777-7", "Кайдашева сім'я", "Іван Нечуй-Левицький", i % 2 == 0 ? "LIB-01" : "LIB-02");
});
Console.WriteLine($"Унікальних екземплярів у 8 потоках: {hashes.Distinct().Count()}");
Console.WriteLine($"Викликів приватного конструктора: {BookHubRegistry.ConstructorCalls}");
Console.WriteLine($"\nСтатистика хабу: {BookHubRegistry.Instance.GetStatistics()}");

// --- Клієнти реєстру ---
class LibrarianDesk(string name)
{
    public void Setup()
    {
        var hub = BookHubRegistry.Instance;
        hub.RegisterLibrary("LIB-01", "Центральна міська бібліотека", "Шевченківський р-н");
        hub.RegisterLibrary("LIB-02", "Бібліотека «Сяйво»", "Подільський р-н");
        hub.RegisterLibrary("LIB-03", "Дитяча бібліотека №5", "Оболонський р-н");
        hub.RegisterBook("978-617-12-0001-1", "Тигролови", "Іван Багряний", "LIB-01");
        hub.RegisterBook("978-617-12-0001-1", "Тигролови", "Іван Багряний", "LIB-02");
        hub.RegisterBook("978-617-12-0002-8", "Захар Беркут", "Іван Франко", "LIB-03");
        Console.WriteLine($"[{name}] зареєстровано бібліотеки та книги. {hub.GetStatistics()}\n");
    }
}

class ReaderKiosk(string location)
{
    public string Search(string isbn)
    {
        var found = BookHubRegistry.Instance.FindAvailable(isbn);
        return $"[{location}] пошук {isbn}: " +
               string.Join("; ", found.Select(f => $"{f.Library.Name} — {f.Available} прим."));
    }

    public string Borrow(string isbn, string reader) => $"[{location}] " + BookHubRegistry.Instance.Lend(isbn, reader);
}
