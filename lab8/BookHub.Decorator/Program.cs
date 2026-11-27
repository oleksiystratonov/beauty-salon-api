using BookHub.Decorator;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine("=== ЛР8, Завдання 2. Decorator — додаткові опції видачі книг «Книжкового хабу» ===\n");

var audit = new List<string>();

// 1. Базова видача без опцій
ILoanService basic = new BasicLoanService();
Console.WriteLine("1) " + basic.Lend("Тигролови", "Іван Мороз"));

// 2. Студенту потрібен довший строк і нагадування
ILoanService student = new SmsReminderDecorator(new ExtendedLoanDecorator(new BasicLoanService()), "+380501112233");
Console.WriteLine("2) " + student.Lend("Інтернат", "Дарина Коваль"));

// 3. Маломобільному читачу — доставка, продовження двічі, нагадування та журнал
ILoanService delivery =
    new AuditLogDecorator(
        new SmsReminderDecorator(
            new HomeDeliveryDecorator(
                new ExtendedLoanDecorator(
                    new ExtendedLoanDecorator(new BasicLoanService())),
                "вул. Січових Стрільців, 12"),
            "+380671234567"),
        audit);
Console.WriteLine("3) " + delivery.Lend("Лісова пісня", "Галина Іванівна"));

// 4. Рідкісне видання — лише зі страхуванням, опції додаються під час виконання за умовами
ILoanService rare = new BasicLoanService();
var bookValue = 950m;
if (bookValue > 500) rare = new RareBookInsuranceDecorator(rare, bookValue);
rare = new AuditLogDecorator(rare, audit);
Console.WriteLine("4) " + rare.Lend("Кобзар (академічне видання)", "Олексій Стратонов"));

Console.WriteLine("\nЖурнал операцій (AuditLogDecorator):");
audit.ForEach(line => Console.WriteLine("   " + line));

Console.WriteLine($"\nТип зовнішнього об'єкта у прикладі 3: {delivery.GetType().Name}; " +
                  $"клієнт працює з ним через ILoanService так само, як з BasicLoanService.");
