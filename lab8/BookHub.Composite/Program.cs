using System.Text;
using BookHub.Composite;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("=== ЛР8, Завдання 1. Composite — каталог «Книжкового хабу» ===\n");

// Побудова дерева: мережа → бібліотека → відділ → полиця → книга
var hub = new CatalogGroup("Книжковий хаб м. Київ", "Мережа");

var central = new CatalogGroup("Центральна міська бібліотека", "Бібліотека");
var fiction = new CatalogGroup("Художня література", "Відділ");
var shelfA = new CatalogGroup("A-1 Українська класика", "Полиця");
shelfA.Add(new Book("Тигролови", "Іван Багряний", 1944, 320m));
shelfA.Add(new Book("Захар Беркут", "Іван Франко", 1883, 280m));
shelfA.Add(new Book("Лісова пісня", "Леся Українка", 1911, 250m));
var shelfB = new CatalogGroup("A-2 Сучасна проза", "Полиця");
shelfB.Add(new Book("Felix Austria", "Софія Андрухович", 2014, 360m));
shelfB.Add(new Book("Інтернат", "Сергій Жадан", 2017, 340m));
fiction.Add(shelfA);
fiction.Add(shelfB);

var science = new CatalogGroup("Наукова література", "Відділ");
science.Add(new Book("Кобзар (академічне видання)", "Тарас Шевченко", 1840, 950m)); // книга прямо у відділі
central.Add(fiction);
central.Add(science);

var kids = new CatalogGroup("Дитяча бібліотека №5", "Бібліотека");
var tales = new CatalogGroup("Б-1 Казки", "Полиця");
tales.Add(new Book("Лис Микита", "Іван Франко", 1890, 210m));
tales.Add(new Book("Мандрівка в Країну Сонця", "Леся Українка", 1906, 190m));
kids.Add(tales);

hub.Add(central);
hub.Add(kids);

// Клієнт працює з деревом через спільний інтерфейс CatalogComponent
var sb = new StringBuilder();
hub.Print(sb);
Console.Write(sb);

Console.WriteLine();
Report(hub);
Report(central);
Report(shelfA);
Report(new Book("Солодка Даруся", "Марія Матіос", 2004, 300m)); // листок — той самий інтерфейс

Console.WriteLine("\nПошук книг Івана Франка в усій мережі:");
foreach (var book in hub.FindByAuthor("Франко"))
    Console.WriteLine($"  «{book.Name}» ({book.Year})");

Console.WriteLine("\nСписання полиці «A-2 Сучасна проза» з відділу:");
fiction.Remove(shelfB);
Report(hub);

try
{
    new Book("Тест", "Автор", 2000, 1m).Add(shelfA);
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"\nПомилка: {ex.Message}");
}

static void Report(CatalogComponent c) =>
    Console.WriteLine($"{c.GetType().Name,-12} «{c.Name}»: книг = {c.CountBooks()}, вартість = {c.GetTotalValue()} грн");
