namespace BookHub.TemplateMethod;

/// <summary>Книга, що надійшла до фонду «Книжкового хабу».</summary>
public class IncomingBook
{
    public required string Title { get; init; }
    public required string Author { get; init; }
    public int Year { get; init; }
    public decimal Price { get; init; }               // ціна купівлі або оціночна вартість
    public string Condition { get; init; } = "нова";  // нова / добра / задовільна / пошкоджена
    public string? InventoryNumber { get; set; }
    public string? Shelf { get; set; }
}

/// <summary>Результат обробки надходження (акт).</summary>
public record IntakeAct(string Process, string Source, List<string> Steps, List<IncomingBook> Accepted,
                        List<string> Rejected, decimal TotalValue);

/// <summary>
/// AbstractClass патерну Template Method. Метод Process задає незмінний скелет алгоритму прийому книг до фонду,
/// а окремі кроки реалізують або перевизначають підкласи.
/// </summary>
public abstract class BookIntakeProcess
{
    private static int _nextNumber = 1000;
    private readonly List<string> _steps = new();

    protected abstract string ProcessName { get; }

    /// <summary>ШАБЛОННИЙ МЕТОД: послідовність кроків однакова для всіх видів надходжень і не перевизначається.</summary>
    public IntakeAct Process(string source, IReadOnlyList<IncomingBook> books)
    {
        _steps.Clear();
        Log($"1. Прийом документів: {DescribeDocuments(source)}");               // абстрактний крок

        var accepted = new List<IncomingBook>();
        var rejected = new List<string>();
        foreach (var book in books)
        {
            if (Accept(book, out string reason)) accepted.Add(book);              // крок з реалізацією за замовчуванням
            else rejected.Add($"«{book.Title}» — {reason}");
        }
        Log($"2. Перевірка стану: прийнято {accepted.Count}, відхилено {rejected.Count}");

        decimal total = 0;
        foreach (var book in accepted)
        {
            book.InventoryNumber = $"{InventoryPrefix}-{_nextNumber++}";
            book.Shelf = ChooseShelf(book);                                        // крок з реалізацією за замовчуванням
            total += Valuate(book);                                                // абстрактний крок
        }
        Log($"3. Каталогізація: присвоєно інвентарні номери з префіксом {InventoryPrefix}");
        Log($"4. Оцінка вартості для балансу: {total:N2} грн");

        if (NeedsQuarantine)                                                       // хук: чи потрібен карантин
            Log("5. Карантин 72 год перед виставленням на полиці (обробка книг, що були в користуванні)");
        else
            Log("5. Карантин не потрібен — книги одразу виставляються на полиці");

        Log($"6. Повідомлення: {Notify(source, accepted.Count)}");                // хук з реалізацією за замовчуванням
        return new IntakeAct(ProcessName, source, new List<string>(_steps), accepted, rejected, total);
    }

    // ----- абстрактні кроки (обов'язково реалізують підкласи) -----
    protected abstract string InventoryPrefix { get; }
    protected abstract string DescribeDocuments(string source);
    protected abstract decimal Valuate(IncomingBook book);

    // ----- кроки з типовою реалізацією (підкласи можуть перевизначити) -----
    protected virtual bool Accept(IncomingBook book, out string reason)
    {
        reason = "книга пошкоджена";
        return book.Condition != "пошкоджена";
    }

    protected virtual string ChooseShelf(IncomingBook book) =>
        book.Year < 1950 ? "Рідкісні видання" : "Новинки";

    // ----- хуки -----
    protected virtual bool NeedsQuarantine => false;
    protected virtual string Notify(string source, int count) => $"бібліотекарів відділу повідомлено про нові книги ({count} шт.)";

    private void Log(string step) => _steps.Add(step);
}

/// <summary>ConcreteClass: купівля книг у постачальника.</summary>
public class PurchaseIntake : BookIntakeProcess
{
    protected override string ProcessName => "Купівля у постачальника";
    protected override string InventoryPrefix => "КП";
    protected override string DescribeDocuments(string source) => $"накладна та рахунок-фактура від «{source}»";
    protected override decimal Valuate(IncomingBook book) => book.Price;   // за ціною купівлі

    // купують лише нові примірники
    protected override bool Accept(IncomingBook book, out string reason)
    {
        reason = $"стан «{book.Condition}», а за договором постачаються лише нові книги — повернення постачальнику";
        return book.Condition == "нова";
    }
}

/// <summary>ConcreteClass: дарунок від читача.</summary>
public class DonationIntake : BookIntakeProcess
{
    protected override string ProcessName => "Дарунок від читача";
    protected override string InventoryPrefix => "ДР";
    protected override string DescribeDocuments(string source) => $"акт дарування, підписаний читачем {source}";

    // вартість — оціночна, зі знижкою за зношеність
    protected override decimal Valuate(IncomingBook book) => book.Condition switch
    {
        "нова" => book.Price,
        "добра" => book.Price * 0.7m,
        _ => book.Price * 0.4m
    };

    protected override bool Accept(IncomingBook book, out string reason)
    {
        if (!base.Accept(book, out reason)) return false;           // базова перевірка + власна
        reason = "видання до 1991 р. у задовільному стані не приймаються (немає попиту)";
        return !(book.Year < 1991 && book.Condition == "задовільна");
    }

    protected override bool NeedsQuarantine => true;               // книги були в користуванні
    protected override string Notify(string source, int count) =>
        $"читачу {source} надіслано подяку; на сайті хабу опубліковано нові надходження ({count} шт.)";
}

/// <summary>ConcreteClass: передача книг з іншої бібліотеки мережі.</summary>
public class TransferIntake : BookIntakeProcess
{
    protected override string ProcessName => "Передача з іншої бібліотеки мережі";
    protected override string InventoryPrefix => "ПБ";
    protected override string DescribeDocuments(string source) => $"акт приймання-передачі від бібліотеки «{source}»";
    protected override decimal Valuate(IncomingBook book) => book.Price;   // балансова вартість переноситься

    // переміщені книги ставлять у фонд обміну
    protected override string ChooseShelf(IncomingBook book) => "Обмінний фонд мережі";
    protected override bool NeedsQuarantine => true;
}
