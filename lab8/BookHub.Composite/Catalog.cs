using System.Text;

namespace BookHub.Composite;

/// <summary>
/// Component: спільний інтерфейс для листків (книга) і контейнерів (мережа, бібліотека, відділ, полиця).
/// Клієнт працює з будь-яким вузлом однаково.
/// </summary>
public abstract class CatalogComponent(string name)
{
    public string Name { get; } = name;

    public abstract int CountBooks();
    public abstract decimal GetTotalValue();
    public abstract IEnumerable<Book> FindByAuthor(string author);
    public abstract void Print(StringBuilder sb, int depth = 0);

    public virtual void Add(CatalogComponent child) =>
        throw new InvalidOperationException($"До «{Name}» не можна додавати вкладені елементи");

    public virtual void Remove(CatalogComponent child) =>
        throw new InvalidOperationException($"«{Name}» не містить вкладених елементів");

    protected static string Indent(int depth) => new(' ', depth * 3);
}

/// <summary>Leaf: книга (примірник у фонді).</summary>
public class Book(string title, string author, int year, decimal price) : CatalogComponent(title)
{
    public string Author { get; } = author;
    public int Year { get; } = year;
    public decimal Price { get; } = price;

    public override int CountBooks() => 1;
    public override decimal GetTotalValue() => Price;

    public override IEnumerable<Book> FindByAuthor(string author) =>
        Author.Contains(author, StringComparison.OrdinalIgnoreCase) ? new[] { this } : Array.Empty<Book>();

    public override void Print(StringBuilder sb, int depth = 0) =>
        sb.AppendLine($"{Indent(depth)}- «{Name}», {Author} ({Year}) — {Price} грн");
}

/// <summary>Composite: вузол каталогу, що містить інші компоненти (рекурсивна агрегація).</summary>
public class CatalogGroup(string name, string kind) : CatalogComponent(name)
{
    private readonly List<CatalogComponent> _children = new();

    public string Kind { get; } = kind;
    public IReadOnlyList<CatalogComponent> Children => _children;

    public override void Add(CatalogComponent child) => _children.Add(child);
    public override void Remove(CatalogComponent child) => _children.Remove(child);

    // Операції делегуються дочірнім елементам рекурсивно
    public override int CountBooks() => _children.Sum(c => c.CountBooks());
    public override decimal GetTotalValue() => _children.Sum(c => c.GetTotalValue());
    public override IEnumerable<Book> FindByAuthor(string author) => _children.SelectMany(c => c.FindByAuthor(author));

    public override void Print(StringBuilder sb, int depth = 0)
    {
        sb.AppendLine($"{Indent(depth)}+ {Kind} «{Name}» [книг: {CountBooks()}, вартість фонду: {GetTotalValue()} грн]");
        foreach (var child in _children)
            child.Print(sb, depth + 1);
    }
}
