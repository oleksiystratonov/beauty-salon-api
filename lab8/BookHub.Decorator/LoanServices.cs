namespace BookHub.Decorator;

/// <summary>Квиток видачі книги: строк, вартість і перелік додаткових опцій.</summary>
public record LoanTicket(string Book, string Reader, int Days, decimal Cost, IReadOnlyList<string> Options)
{
    public override string ToString() =>
        $"«{Book}» → {Reader}: {Days} дн., {Cost} грн; опції: {(Options.Count == 0 ? "немає" : string.Join(", ", Options))}";
}

/// <summary>Component: сервіс видачі книги.</summary>
public interface ILoanService
{
    LoanTicket Lend(string book, string reader);
}

/// <summary>ConcreteComponent: базова безкоштовна видача на 14 днів.</summary>
public class BasicLoanService : ILoanService
{
    public LoanTicket Lend(string book, string reader) => new(book, reader, 14, 0m, Array.Empty<string>());
}

/// <summary>Base Decorator: реалізує той самий інтерфейс і делегує загорнутому об'єкту.</summary>
public abstract class LoanServiceDecorator(ILoanService inner) : ILoanService
{
    protected ILoanService Inner { get; } = inner;

    public virtual LoanTicket Lend(string book, string reader) => Inner.Lend(book, reader);

    protected static LoanTicket With(LoanTicket t, string option, int extraDays = 0, decimal extraCost = 0) =>
        t with { Days = t.Days + extraDays, Cost = t.Cost + extraCost, Options = t.Options.Append(option).ToList() };
}

/// <summary>Продовжений строк: +14 днів за 20 грн.</summary>
public class ExtendedLoanDecorator(ILoanService inner) : LoanServiceDecorator(inner)
{
    public override LoanTicket Lend(string book, string reader) =>
        With(base.Lend(book, reader), "продовження +14 дн.", extraDays: 14, extraCost: 20m);
}

/// <summary>Доставка книги додому кур'єром хабу: 50 грн.</summary>
public class HomeDeliveryDecorator(ILoanService inner, string address) : LoanServiceDecorator(inner)
{
    public override LoanTicket Lend(string book, string reader) =>
        With(base.Lend(book, reader), $"доставка ({address})", extraCost: 50m);
}

/// <summary>SMS-нагадування за 2 дні до повернення: 5 грн.</summary>
public class SmsReminderDecorator(ILoanService inner, string phone) : LoanServiceDecorator(inner)
{
    public override LoanTicket Lend(string book, string reader)
    {
        var ticket = base.Lend(book, reader);
        return With(ticket, $"SMS на {phone} за 2 дні до кінця ({ticket.Days - 2}-й день)", extraCost: 5m);
    }
}

/// <summary>Страхування рідкісного видання: 3% від оціночної вартості.</summary>
public class RareBookInsuranceDecorator(ILoanService inner, decimal bookValue) : LoanServiceDecorator(inner)
{
    public override LoanTicket Lend(string book, string reader) =>
        With(base.Lend(book, reader), $"страхування 3% від {bookValue} грн", extraCost: Math.Round(bookValue * 0.03m, 2));
}

/// <summary>Журналювання операцій — декоратор без зміни квитка (наскрізна функціональність).</summary>
public class AuditLogDecorator(ILoanService inner, List<string> log) : LoanServiceDecorator(inner)
{
    public override LoanTicket Lend(string book, string reader)
    {
        var ticket = base.Lend(book, reader);
        log.Add($"{DateTime.Now:HH:mm:ss} видача «{book}» читачу {reader}, сума {ticket.Cost} грн");
        return ticket;
    }
}
