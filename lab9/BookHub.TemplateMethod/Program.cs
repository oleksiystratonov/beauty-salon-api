using System.Text;
using BookHub.TemplateMethod;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("=== ЛР9, Завдання 1. Template Method — прийом книг до фонду «Книжкового хабу» ===\n");

void Print(IntakeAct act)
{
    Console.WriteLine($"--- {act.Process} ({act.Source}) ---");
    foreach (var s in act.Steps) Console.WriteLine("  " + s);
    foreach (var b in act.Accepted)
        Console.WriteLine($"    + {b.InventoryNumber,-8} «{b.Title}», {b.Author}, {b.Year} → {b.Shelf}");
    foreach (var r in act.Rejected) Console.WriteLine($"    - {r}");
    Console.WriteLine();
}

// клієнт працює з усіма процесами через базовий клас і викликає лише шаблонний метод Process
var intakes = new (BookIntakeProcess Process, string Source, IncomingBook[] Books)[]
{
    (new PurchaseIntake(), "ТОВ «Книгарня Є»", new[]
    {
        new IncomingBook { Title = "Доця", Author = "Тамара Горіха Зерня", Year = 2019, Price = 320m },
        new IncomingBook { Title = "Амадока", Author = "Софія Андрухович", Year = 2020, Price = 590m },
        new IncomingBook { Title = "Ворошиловград", Author = "Сергій Жадан", Year = 2010, Price = 280m, Condition = "добра" },
    }),
    (new DonationIntake(), "Ковальчук М. П.", new[]
    {
        new IncomingBook { Title = "Кобзар", Author = "Тарас Шевченко", Year = 1940, Price = 1500m, Condition = "добра" },
        new IncomingBook { Title = "Собор", Author = "Олесь Гончар", Year = 1968, Price = 150m, Condition = "задовільна" },
        new IncomingBook { Title = "Маруся Чурай", Author = "Ліна Костенко", Year = 1999, Price = 200m, Condition = "добра" },
        new IncomingBook { Title = "Чорна рада", Author = "Пантелеймон Куліш", Year = 2005, Price = 180m, Condition = "пошкоджена" },
    }),
    (new TransferIntake(), "Бібліотека ім. Лесі Українки", new[]
    {
        new IncomingBook { Title = "Тигролови", Author = "Іван Багряний", Year = 1991, Price = 210m, Condition = "добра" },
        new IncomingBook { Title = "Місто", Author = "Валер'ян Підмогильний", Year = 2017, Price = 240m, Condition = "задовільна" },
    }),
};

decimal total = 0;
foreach (var (process, source, books) in intakes)
{
    var act = process.Process(source, books);
    Print(act);
    total += act.TotalValue;
}
Console.WriteLine($"Разом за день до фонду прийнято на суму {total:N2} грн");
