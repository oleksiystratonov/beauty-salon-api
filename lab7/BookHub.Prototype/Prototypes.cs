namespace BookHub.Prototype;

/// <summary>Інтерфейс прототипу: поверхнева та глибока копія.</summary>
public interface IPrototype<out T>
{
    T ShallowClone();
    T DeepClone();
}

/// <summary>Абонемент читача «Книжкового хабу» — складний об'єкт, що створюється копіюванням шаблону.</summary>
public class ReaderCard : IPrototype<ReaderCard>
{
    public string CardNumber { get; set; } = string.Empty;
    public string ReaderName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int MaxBooks { get; set; }
    public int LoanDays { get; set; }
    public decimal LateFeePerDay { get; set; }
    public LoanPolicy Policy { get; set; } = new();
    public List<string> AllowedSections { get; set; } = new();

    /// <summary>Поверхнева копія: посилальні поля (Policy, AllowedSections) спільні з оригіналом.</summary>
    public ReaderCard ShallowClone() => (ReaderCard)MemberwiseClone();

    /// <summary>Глибока копія: вкладені об'єкти та колекції копіюються.</summary>
    public ReaderCard DeepClone()
    {
        var copy = (ReaderCard)MemberwiseClone();
        copy.Policy = Policy.DeepClone();
        copy.AllowedSections = new List<string>(AllowedSections);
        return copy;
    }

    public override string ToString() =>
        $"{CardNumber,-10} {ReaderName,-18} {Category,-9} книг: {MaxBooks,2}, днів: {LoanDays,2}, " +
        $"пеня: {LateFeePerDay,4} грн/день, продовжень: {Policy.MaxRenewals}, онлайн-резерв: {(Policy.OnlineReservation ? "так" : "ні")}, " +
        $"розділи: {string.Join(", ", AllowedSections)}";
}

/// <summary>Вкладена політика видачі (посилальний тип — демонструє різницю shallow/deep).</summary>
public class LoanPolicy : IPrototype<LoanPolicy>
{
    public int MaxRenewals { get; set; }
    public bool OnlineReservation { get; set; }
    public bool InterLibraryLoan { get; set; }

    public LoanPolicy ShallowClone() => (LoanPolicy)MemberwiseClone();
    public LoanPolicy DeepClone() => (LoanPolicy)MemberwiseClone(); // містить лише значущі типи
}

/// <summary>Реєстр прототипів: зберігає налаштовані шаблони абонементів і видає їх копії.</summary>
public class ReaderCardRegistry
{
    private readonly Dictionary<string, ReaderCard> _templates = new();
    private int _counter = 1000;

    public void Register(string key, ReaderCard template) => _templates[key] = template;

    public IEnumerable<string> Keys => _templates.Keys;

    public ReaderCard Create(string key, string readerName)
    {
        if (!_templates.TryGetValue(key, out var template))
            throw new KeyNotFoundException($"Шаблон абонемента «{key}» не зареєстровано");

        var card = template.DeepClone();
        card.ReaderName = readerName;
        card.CardNumber = $"KH-{++_counter}";
        return card;
    }
}
