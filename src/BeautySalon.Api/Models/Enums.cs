namespace BeautySalon.Api.Models;

/// <summary>Категорія процедури прейскуранта.</summary>
public enum ServiceCategory
{
    Hair,      // Перукарські послуги
    Nails,     // Манікюр / педикюр
    Massage,   // Масаж
    Skincare,  // Косметологія, догляд за шкірою
    Spa,       // SPA-програми
    Makeup     // Макіяж
}

/// <summary>Життєвий цикл візиту (запису) клієнта.</summary>
public enum VisitStatus
{
    Booked,          // Слот заброньовано, аванс внесено
    InService,       // Клієнт прибув, процедура триває
    ServiceFinished, // Послуги надано, матеріали списано, очікує оплати
    Completed,       // Оплачено на касі, візит закрито
    NoShow,          // Клієнт не з'явився — аванс утримано як штраф
    Cancelled        // Запис скасовано
}

/// <summary>Ролі користувачів системи.</summary>
public static class Roles
{
    public const string User = "User";
    public const string Admin = "Admin";
}
