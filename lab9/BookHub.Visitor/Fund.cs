namespace BookHub.Visitor;

// ======================= Element-и: одиниці фонду «Книжкового хабу» =======================

/// <summary>Element: одиниця фонду, яка вміє «прийняти відвідувача».</summary>
public interface IFundItem
{
    string Title { get; }
    void Accept(IFundVisitor visitor);
}

/// <summary>Друкована книга.</summary>
public class PrintedBook(string title, string author, int year, decimal price, int daysOverdue = 0) : IFundItem
{
    public string Title { get; } = title;
    public string Author { get; } = author;
    public int Year { get; } = year;
    public decimal Price { get; } = price;
    public int DaysOverdue { get; } = daysOverdue;     // скільки днів читач затримує книгу (0 — на полиці)
    public void Accept(IFundVisitor visitor) => visitor.Visit(this);   // подвійна диспетчеризація
}

/// <summary>Періодичне видання (журнал).</summary>
public class Magazine(string title, int issue, int year, decimal price, int daysOverdue = 0) : IFundItem
{
    public string Title { get; } = title;
    public int Issue { get; } = issue;
    public int Year { get; } = year;
    public decimal Price { get; } = price;
    public int DaysOverdue { get; } = daysOverdue;
    public void Accept(IFundVisitor visitor) => visitor.Visit(this);
}

/// <summary>Аудіокнига за ліцензією.</summary>
public class AudioBook(string title, string narrator, double hours, decimal licensePrice, int activeLicenses) : IFundItem
{
    public string Title { get; } = title;
    public string Narrator { get; } = narrator;
    public double Hours { get; } = hours;
    public decimal LicensePrice { get; } = licensePrice;
    public int ActiveLicenses { get; } = activeLicenses;
    public void Accept(IFundVisitor visitor) => visitor.Visit(this);
}

/// <summary>Рідкісне видання (не видається додому, зберігається в сховищі).</summary>
public class RareEdition(string title, int year, decimal appraisedValue, double humidity) : IFundItem
{
    public string Title { get; } = title;
    public int Year { get; } = year;
    public decimal AppraisedValue { get; } = appraisedValue;
    public double Humidity { get; } = humidity;   // поточна вологість у сховищі, %
    public void Accept(IFundVisitor visitor) => visitor.Visit(this);
}

// ======================= Visitor-и: операції над фондом =======================

/// <summary>Visitor: для кожного конкретного типу елемента — окремий метод Visit.</summary>
public interface IFundVisitor
{
    void Visit(PrintedBook book);
    void Visit(Magazine magazine);
    void Visit(AudioBook audio);
    void Visit(RareEdition rare);
}

/// <summary>ConcreteVisitor 1: страхова вартість фонду (різні правила для кожного типу).</summary>
public class InsuranceVisitor : IFundVisitor
{
    public decimal Total { get; private set; }
    public List<string> Lines { get; } = new();

    private void Add(string text, decimal sum) { Total += sum; Lines.Add($"{text,-56}{sum,12:N2} грн"); }

    public void Visit(PrintedBook b) => Add($"Книга «{b.Title}» (ціна × 1,2)", b.Price * 1.2m);
    public void Visit(Magazine m) => Add($"Журнал «{m.Title}» №{m.Issue} (50% ціни)", m.Price * 0.5m);
    public void Visit(AudioBook a) => Add($"Аудіокнига «{a.Title}» ({a.ActiveLicenses} ліц.)", a.LicensePrice * a.ActiveLicenses);
    public void Visit(RareEdition r) =>
        Add($"Рідкісне «{r.Title}» ({DateTime.Today.Year - r.Year} р., ×{Factor(r):0.0})", r.AppraisedValue * Factor(r));

    // що старіше видання — то вищий коефіцієнт
    private static decimal Factor(RareEdition r) => DateTime.Today.Year - r.Year > 100 ? 2.0m : 1.5m;
}

/// <summary>ConcreteVisitor 2: штрафи за прострочення повернення.</summary>
public class LateFeeVisitor : IFundVisitor
{
    public decimal Total { get; private set; }
    public List<string> Lines { get; } = new();

    public void Visit(PrintedBook b) => Fee(b.Title, b.DaysOverdue, 2m, b.Price);
    public void Visit(Magazine m) => Fee($"{m.Title} №{m.Issue}", m.DaysOverdue, 1m, m.Price);
    public void Visit(AudioBook a) { }       // ліцензія сама відкликається після строку — штрафу немає
    public void Visit(RareEdition r) { }     // рідкісні видання додому не видаються

    // штраф = ставка × дні, але не більше вартості примірника
    private void Fee(string title, int days, decimal ratePerDay, decimal cap)
    {
        if (days <= 0) return;
        decimal fee = Math.Min(days * ratePerDay, cap);
        Total += fee;
        Lines.Add($"«{title}»: {days} дн. × {ratePerDay:0} грн = {fee:N2} грн{(fee == cap ? " (обмежено вартістю)" : "")}");
    }
}

/// <summary>ConcreteVisitor 3: план обслуговування фонду (що зробити з кожною одиницею).</summary>
public class MaintenancePlanVisitor : IFundVisitor
{
    public List<string> Tasks { get; } = new();

    public void Visit(PrintedBook b)
    {
        if (DateTime.Today.Year - b.Year > 30) Tasks.Add($"Книга «{b.Title}»: перевірити палітурку, за потреби — реставрація");
    }
    public void Visit(Magazine m)
    {
        if (DateTime.Today.Year - m.Year > 5) Tasks.Add($"Журнал «{m.Title}» №{m.Issue}: перенести в архів періодики");
    }
    public void Visit(AudioBook a)
    {
        if (a.ActiveLicenses < 3) Tasks.Add($"Аудіокнига «{a.Title}»: докупити ліцензії (зараз {a.ActiveLicenses})");
    }
    public void Visit(RareEdition r)
    {
        if (r.Humidity is < 45 or > 55)
            Tasks.Add($"Рідкісне «{r.Title}»: вологість {r.Humidity}% поза нормою 45–55% — налаштувати клімат-контроль");
    }
}

/// <summary>ObjectStructure: фонд бібліотеки, що проводить відвідувача по всіх елементах.</summary>
public class LibraryFund(string name)
{
    private readonly List<IFundItem> _items = new();
    public string Name { get; } = name;
    public int Count => _items.Count;

    public void Add(IFundItem item) => _items.Add(item);

    public void Accept(IFundVisitor visitor)
    {
        foreach (var item in _items) item.Accept(visitor);
    }
}
