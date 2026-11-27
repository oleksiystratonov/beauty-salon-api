using System.Collections.Concurrent;
using System.Globalization;

namespace BeautySalon.Api.Services.Receipts;

/// <summary>
/// Flyweight: незмінний тип рядка чека з ВНУТРІШНІМ (спільним) станом —
/// вид позиції, назва, одиниця виміру, ціна за одиницю.
/// Один об'єкт використовується в тисячах рядків різних чеків.
/// </summary>
public sealed class ReceiptLineType(string kind, string name, string unit, decimal unitPrice)
{
    public string Kind { get; } = kind;
    public string Name { get; } = name;
    public string Unit { get; } = unit;
    public decimal UnitPrice { get; } = unitPrice;

    /// <summary>Операція отримує ЗОВНІШНІЙ стан (кількість, знижка) як параметри.</summary>
    public string Render(double quantity, decimal discount)
    {
        var amount = Amount(quantity, discount);
        var qty = quantity.ToString("0.###", CultureInfo.InvariantCulture);
        var disc = discount > 0 ? $" (знижка {discount:0.00})" : string.Empty;
        return $"{Kind}: {Name} — {qty} {Unit} × {UnitPrice:0.00} = {amount:0.00} грн{disc}";
    }

    public decimal Amount(double quantity, decimal discount) =>
        Math.Round(UnitPrice * (decimal)quantity - discount, 2);
}

/// <summary>
/// Flyweight Factory: повертає існуючий легковаговик із пулу або створює новий.
/// Зареєстрована в DI як Singleton — пул спільний для всіх HTTP-запитів.
/// </summary>
public class ReceiptLineTypeFactory
{
    private readonly ConcurrentDictionary<string, ReceiptLineType> _pool = new();
    private long _requests;

    public ReceiptLineType Get(string kind, string name, string unit, decimal unitPrice)
    {
        Interlocked.Increment(ref _requests);
        var key = $"{kind}|{name}|{unit}|{unitPrice.ToString(CultureInfo.InvariantCulture)}";
        return _pool.GetOrAdd(key, _ => new ReceiptLineType(kind, name, unit, unitPrice));
    }

    /// <summary>Кількість унікальних легковаговиків у пулі.</summary>
    public int PoolSize => _pool.Count;

    /// <summary>Загальна кількість запитів на рядки чеків.</summary>
    public long Requests => Interlocked.Read(ref _requests);

    public IEnumerable<string> PooledNames => _pool.Values.Select(t => $"{t.Kind}: {t.Name} ({t.UnitPrice:0.00})").OrderBy(x => x);
}

/// <summary>Контекст рядка чека: посилання на легковаговик + зовнішній стан.</summary>
public record ReceiptLine(ReceiptLineType Type, double Quantity, decimal Discount)
{
    public decimal Amount => Type.Amount(Quantity, Discount);
    public string Text => Type.Render(Quantity, Discount);
}
