namespace BeautySalon.Api.Settings;

/// <summary>Параметри підключення до MongoDB (секція "MongoDbSettings" у appsettings.json).</summary>
public class MongoDbSettings
{
    public string ConnectionString { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = string.Empty;
}

/// <summary>Параметри JWT (секція "JwtSettings").</summary>
public class JwtSettings
{
    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int AccessTokenExpirationMinutes { get; set; } = 60;
    public int RefreshTokenExpirationDays { get; set; } = 30;
}

/// <summary>Обліковий запис адміністратора, що створюється при першому запуску.</summary>
public class AdminSeedSettings
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

/// <summary>Сталі назви колекцій MongoDB.</summary>
public static class CollectionNames
{
    public const string Stylists = "stylists";
    public const string SalonServices = "salon_services";
    public const string Materials = "materials";
    public const string Clients = "clients";
    public const string Appointments = "appointment_visits";
    public const string Users = "users";
}
