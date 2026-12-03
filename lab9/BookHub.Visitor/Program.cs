using System.Text;
using BookHub.Visitor;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("=== ЛР9, Завдання 2. Visitor — операції над фондом «Книжкового хабу» ===\n");

var fund = new LibraryFund("Центральна міська бібліотека");
fund.Add(new PrintedBook("Тигролови", "Іван Багряний", 1991, 210m, daysOverdue: 12));
fund.Add(new PrintedBook("Доця", "Тамара Горіха Зерня", 2019, 320m));
fund.Add(new PrintedBook("Лісова пісня", "Леся Українка", 1987, 90m, daysOverdue: 60));
fund.Add(new Magazine("Країна", 41, 2025, 70m, daysOverdue: 5));
fund.Add(new Magazine("Всесвіт", 7, 2016, 45m));
fund.Add(new AudioBook("Амадока", "Софія Андрухович", 31.5, 450m, activeLicenses: 2));
fund.Add(new AudioBook("Інтернат", "Сергій Жадан", 9.0, 300m, activeLicenses: 5));
fund.Add(new RareEdition("Кобзар (прижиттєве видання)", 1860, 85_000m, humidity: 58));
fund.Add(new RareEdition("Енеїда (ілюстр. Базилевича)", 1968, 6_500m, humidity: 50));
Console.WriteLine($"Фонд «{fund.Name}»: {fund.Count} одиниць 4 різних типів\n");

// ті самі елементи обходять три різні відвідувачі — класи елементів при цьому не змінюються
var insurance = new InsuranceVisitor();
fund.Accept(insurance);
Console.WriteLine("1) InsuranceVisitor — страхова вартість:");
insurance.Lines.ForEach(l => Console.WriteLine("   " + l));
Console.WriteLine($"   {"РАЗОМ",-56}{insurance.Total,12:N2} грн\n");

var fees = new LateFeeVisitor();
fund.Accept(fees);
Console.WriteLine("2) LateFeeVisitor — штрафи за прострочення:");
fees.Lines.ForEach(l => Console.WriteLine("   " + l));
Console.WriteLine($"   Разом до сплати: {fees.Total:N2} грн (аудіокниги й рідкісні видання — без штрафів)\n");

var plan = new MaintenancePlanVisitor();
fund.Accept(plan);
Console.WriteLine("3) MaintenancePlanVisitor — план обслуговування фонду:");
plan.Tasks.ForEach(t => Console.WriteLine("   • " + t));
