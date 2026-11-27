using BeautySalon.Api.Models;
using BeautySalon.Api.Repositories;
using BeautySalon.Api.Services.Auth;
using BeautySalon.Api.Settings;
using Microsoft.Extensions.Options;

namespace BeautySalon.Api.Data;

/// <summary>Початкове наповнення БД: обліковий запис адміністратора та (опційно) демо-дані салону.</summary>
public class DataSeeder(
    IUserRepository users,
    IPasswordHasher hasher,
    IMaterialRepository materials,
    ISalonServiceRepository services,
    IStylistRepository stylists,
    IClientRepository clients,
    IOptions<AdminSeedSettings> adminOptions,
    IConfiguration configuration,
    TimeProvider clock)
{
    public async Task SeedAsync()
    {
        await SeedAdminAsync();
        if (configuration.GetValue<bool>("SeedDemoData"))
            await SeedDemoDataAsync();
    }

    private async Task SeedAdminAsync()
    {
        var admin = adminOptions.Value;
        if (string.IsNullOrWhiteSpace(admin.Email) || await users.AnyAdminAsync()) return;

        await users.CreateAsync(new AppUser
        {
            Email = admin.Email.ToLowerInvariant(),
            FullName = "Адміністратор салону",
            PasswordHash = hasher.Hash(admin.Password),
            Role = Roles.Admin,
            CreatedAt = clock.GetUtcNow().UtcDateTime
        });
    }

    private async Task SeedDemoDataAsync()
    {
        if ((await services.GetAllAsync()).Count > 0) return;

        var dye = new Material { Name = "Фарба для волосся професійна", Unit = "мл", QuantityInStock = 1000 };
        var oxidant = new Material { Name = "Оксидант 6%", Unit = "мл", QuantityInStock = 2000 };
        var serum = new Material { Name = "Сироватка відновлювальна", Unit = "мл", QuantityInStock = 300 };
        var oil = new Material { Name = "Масажна олія", Unit = "мл", QuantityInStock = 1500 };
        var gel = new Material { Name = "Гель-лак", Unit = "г", QuantityInStock = 200 };
        var mask = new Material { Name = "Тканинна доглядова маска", Unit = "шт", QuantityInStock = 40 };
        var shampoo = new Material { Name = "Шампунь професійний", Unit = "мл", QuantityInStock = 5000 };
        foreach (var m in new[] { dye, oxidant, serum, oil, gel, mask, shampoo })
            await materials.CreateAsync(m);

        var haircut = new SalonService { Name = "Жіноча стрижка", Category = ServiceCategory.Hair, Price = 650, DurationMinutes = 60 };
        var coloring = new SalonService { Name = "Складне фарбування", Category = ServiceCategory.Hair, Price = 2400, DurationMinutes = 90 };
        var manicure = new SalonService { Name = "Манікюр з покриттям гель-лак", Category = ServiceCategory.Nails, Price = 550, DurationMinutes = 75 };
        var massage = new SalonService { Name = "Класичний масаж спини", Category = ServiceCategory.Massage, Price = 800, DurationMinutes = 60 };
        var careMask = new SalonService { Name = "Доглядова маска", Category = ServiceCategory.Skincare, Price = 250, DurationMinutes = 15, IsAddon = true };
        var wash = new SalonService { Name = "Миття голови", Category = ServiceCategory.Hair, Price = 150, DurationMinutes = 10, IsAddon = true };

        coloring.Materials = new() { new() { MaterialId = dye.Id!, Quantity = 60 }, new() { MaterialId = oxidant.Id!, Quantity = 90 } };
        haircut.Materials = new() { new() { MaterialId = serum.Id!, Quantity = 5 } };
        manicure.Materials = new() { new() { MaterialId = gel.Id!, Quantity = 2 } };
        massage.Materials = new() { new() { MaterialId = oil.Id!, Quantity = 30 } };
        careMask.Materials = new() { new() { MaterialId = mask.Id!, Quantity = 1 }, new() { MaterialId = serum.Id!, Quantity = 3 } };
        wash.Materials = new() { new() { MaterialId = shampoo.Id!, Quantity = 20 } };
        foreach (var s in new[] { haircut, coloring, manicure, massage, careMask, wash })
            await services.CreateAsync(s);

        var weekdays = new List<DayOfWeek> { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
        await stylists.CreateAsync(new Stylist
        {
            FullName = "Олена Коваль", Phone = "+380671112233", Specialization = "Перукар-колорист", Rating = 4.9,
            ServiceIds = { haircut.Id!, coloring.Id!, careMask.Id!, wash.Id! },
            WorkingDays = weekdays.Concat(new[] { DayOfWeek.Saturday }).ToList()
        });
        await stylists.CreateAsync(new Stylist
        {
            FullName = "Ірина Мельник", Phone = "+380502223344", Specialization = "Майстер манікюру", Rating = 4.7,
            ServiceIds = { manicure.Id!, careMask.Id! }, WorkingDays = weekdays
        });
        await stylists.CreateAsync(new Stylist
        {
            FullName = "Андрій Савчук", Phone = "+380933334455", Specialization = "Масажист", Rating = 4.8,
            ServiceIds = { massage.Id! }, WorkingDays = weekdays, WorkStartHour = 10, WorkEndHour = 19
        });

        await clients.CreateAsync(new Client { FullName = "Марія Петренко", Phone = "+380661234567", Email = "maria@example.com", HasVipCard = true });
        await clients.CreateAsync(new Client { FullName = "Софія Бондар", Phone = "+380979876543", Email = "sofia@example.com" });
    }
}
