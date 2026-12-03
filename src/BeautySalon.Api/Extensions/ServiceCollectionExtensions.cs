using System.Text;
using BeautySalon.Api.Data;
using BeautySalon.Api.Mapping;
using BeautySalon.Api.Repositories;
using BeautySalon.Api.Services;
using BeautySalon.Api.Services.Auth;
using BeautySalon.Api.Services.Commands;
using BeautySalon.Api.Services.Pricing;
using BeautySalon.Api.Services.Receipts;
using BeautySalon.Api.Settings;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Driver;

namespace BeautySalon.Api.Extensions;

/// <summary>Реєстрація залежностей у вбудованому DI-контейнері ASP.NET Core.</summary>
public static class ServiceCollectionExtensions
{
    private static bool _conventionsRegistered;

    /// <summary>MongoDB: налаштування, IMongoClient (Singleton), IMongoDatabase, репозиторії (Scoped).</summary>
    public static IServiceCollection AddMongo(this IServiceCollection services, IConfiguration configuration)
    {
        if (!_conventionsRegistered)
        {
            // Enum зберігаються в БД як рядки, зайві поля документів ігноруються
            ConventionRegistry.Register("SalonConventions", new ConventionPack
            {
                new EnumRepresentationConvention(BsonType.String),
                new IgnoreExtraElementsConvention(true)
            }, _ => true);
            _conventionsRegistered = true;
        }

        services.Configure<MongoDbSettings>(configuration.GetSection(nameof(MongoDbSettings)));
        services.AddSingleton<IMongoClient>(sp =>
            new MongoClient(sp.GetRequiredService<IOptions<MongoDbSettings>>().Value.ConnectionString));
        services.AddSingleton(sp =>
            sp.GetRequiredService<IMongoClient>()
              .GetDatabase(sp.GetRequiredService<IOptions<MongoDbSettings>>().Value.DatabaseName));

        services.AddScoped<IStylistRepository, StylistRepository>();
        services.AddScoped<ISalonServiceRepository, SalonServiceRepository>();
        services.AddScoped<IMaterialRepository, MaterialRepository>();
        services.AddScoped<IClientRepository, ClientRepository>();
        services.AddScoped<IAppointmentRepository, AppointmentRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        return services;
    }

    /// <summary>Сервіси бізнес-логіки (Scoped) та AutoMapper.</summary>
    public static IServiceCollection AddBusinessServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddAutoMapper(cfg =>
        {
            cfg.LicenseKey = configuration["AutoMapper:LicenseKey"];
            cfg.AddProfile<MappingProfile>();
        });

        services.AddScoped<IStylistService, StylistService>();
        services.AddScoped<ISalonServiceCatalog, SalonServiceCatalog>();
        services.AddScoped<IMaterialService, MaterialService>();
        services.AddScoped<IClientService, ClientService>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<IVisitProcessingService, VisitProcessingService>();
        services.AddScoped<ICheckoutService, CheckoutService>();
        services.AddSingleton<IPricingCreatorSelector, PricingCreatorSelector>(); // ЛР7: Factory Method
        services.AddSingleton<ReceiptLineTypeFactory>();                          // ЛР8: пул легковаговиків
        services.AddScoped<IReceiptService, ReceiptService>();
        services.AddSingleton<AdminCommandInvoker>();                             // ЛР9: Invoker патерну Command

        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<DataSeeder>();
        return services;
    }

    /// <summary>JWT Bearer автентифікація та рольова авторизація.</summary>
    public static IServiceCollection AddJwtAuth(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtSettings>(configuration.GetSection(nameof(JwtSettings)));
        services.Configure<AdminSeedSettings>(configuration.GetSection("AdminSeed"));
        var jwt = configuration.GetSection(nameof(JwtSettings)).Get<JwtSettings>() ?? new JwtSettings();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SecretKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero // прострочений токен відхиляється одразу
                };
            });
        services.AddAuthorization();
        return services;
    }

    /// <summary>Swagger UI з кнопкою Authorize для передавання Bearer-токена.</summary>
    public static IServiceCollection AddSwaggerWithJwt(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Beauty Salon & Spa API",
                Version = "v1",
                Description = "Трирівневий REST API салону краси (Controller – Service – Repository – MongoDB)"
            });
            c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Вставте access token (без префікса Bearer)"
            });
            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                    },
                    Array.Empty<string>()
                }
            });
        });
        return services;
    }
}
