using BookHub.Prototype;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine("=== ЛР7, Завдання 2. Prototype — абонементи читачів «Книжкового хабу» ===\n");

// 1. Налаштування прототипів (шаблонів) один раз
var registry = new ReaderCardRegistry();
registry.Register("Student", new ReaderCard
{
    Category = "Студент", MaxBooks = 10, LoanDays = 30, LateFeePerDay = 2,
    Policy = new LoanPolicy { MaxRenewals = 2, OnlineReservation = true, InterLibraryLoan = true },
    AllowedSections = { "Навчальна", "Художня", "Наукова" }
});
registry.Register("Child", new ReaderCard
{
    Category = "Дитячий", MaxBooks = 3, LoanDays = 14, LateFeePerDay = 0,
    Policy = new LoanPolicy { MaxRenewals = 1, OnlineReservation = false },
    AllowedSections = { "Дитяча", "Комікси" }
});
registry.Register("Senior", new ReaderCard
{
    Category = "Пенсійний", MaxBooks = 5, LoanDays = 45, LateFeePerDay = 1,
    Policy = new LoanPolicy { MaxRenewals = 3, OnlineReservation = true },
    AllowedSections = { "Художня", "Періодика" }
});
Console.WriteLine("Зареєстровані прототипи: " + string.Join(", ", registry.Keys) + "\n");

// 2. Створення нових абонементів клонуванням шаблонів (без повторної конфігурації)
var cards = new[]
{
    registry.Create("Student", "Олексій Стратонов"),
    registry.Create("Student", "Дарина Коваль"),
    registry.Create("Child", "Максим Савчук"),
    registry.Create("Senior", "Галина Іванівна")
};
foreach (var card in cards) Console.WriteLine(card);

// 3. Персоналізація копії не змінює шаблон (глибока копія)
cards[1].AllowedSections.Add("Рідкісні видання");
cards[1].Policy.MaxRenewals = 5;
var fresh = registry.Create("Student", "Новий студент");
Console.WriteLine($"\nПісля зміни картки {cards[1].CardNumber}:");
Console.WriteLine($"  змінена картка: продовжень {cards[1].Policy.MaxRenewals}, розділів {cards[1].AllowedSections.Count}");
Console.WriteLine($"  нова з шаблону: продовжень {fresh.Policy.MaxRenewals}, розділів {fresh.AllowedSections.Count}");

// 4. Порівняння shallow і deep copy
Console.WriteLine("\n--- Shallow vs Deep copy ---");
var original = registry.Create("Senior", "Оригінал");
var shallow = original.ShallowClone();
var deep = original.DeepClone();
shallow.Policy.OnlineReservation = false;
shallow.AllowedSections.Add("Аудіокниги");
Console.WriteLine($"ReferenceEquals(original.Policy, shallow.Policy) = {ReferenceEquals(original.Policy, shallow.Policy)}");
Console.WriteLine($"ReferenceEquals(original.Policy, deep.Policy)    = {ReferenceEquals(original.Policy, deep.Policy)}");
Console.WriteLine($"Оригінал після зміни shallow-копії: онлайн-резерв = {original.Policy.OnlineReservation}, розділи = {string.Join(", ", original.AllowedSections)}");
Console.WriteLine($"Deep-копія залишилась незмінною:   онлайн-резерв = {deep.Policy.OnlineReservation}, розділи = {string.Join(", ", deep.AllowedSections)}");
