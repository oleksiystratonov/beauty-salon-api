using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Mongo2Go;
using MongoDB.Driver;

namespace BeautySalon.IntegrationTests;

/// <summary>
/// Тестовий вебхост у пам'яті. Підключення до робочої MongoDB замінюється
/// тимчасовим екземпляром MongoDbRunner (Mongo2Go), який знищується після тестів.
/// </summary>
public class SalonApiFactory : WebApplicationFactory<Program>
{
    public const string DatabaseName = "BeautySalonIntegrationTests";
    public const string AdminEmail = "admin@salon.ua";
    public const string AdminPassword = "Admin12345";

    private readonly MongoDbRunner _runner = MongoDbRunner.Start();

    public IMongoDatabase Database => Services.GetRequiredService<IMongoDatabase>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("SeedDemoData", "false");
        builder.UseSetting("AdminSeed:Email", AdminEmail);
        builder.UseSetting("AdminSeed:Password", AdminPassword);

        builder.ConfigureTestServices(services =>
        {
            // Підміна IMongoClient / IMongoDatabase на тимчасовий інстанс Mongo2Go
            services.RemoveAll<IMongoClient>();
            services.RemoveAll<IMongoDatabase>();
            services.AddSingleton<IMongoClient>(_ => new MongoClient(_runner.ConnectionString));
            services.AddSingleton(sp => sp.GetRequiredService<IMongoClient>().GetDatabase(DatabaseName));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _runner.Dispose();
    }
}

internal static class ServiceCollectionTestExtensions
{
    public static void RemoveAll<T>(this IServiceCollection services)
    {
        foreach (var d in services.Where(d => d.ServiceType == typeof(T)).ToList())
            services.Remove(d);
    }
}
