using System.Text.Json.Serialization;
using BeautySalon.Api.Common;
using BeautySalon.Api.Data;
using BeautySalon.Api.Extensions;
using FluentValidation;
using FluentValidation.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Контролери + Enum у JSON як рядки
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// 2. FluentValidation (автоматична валідація DTO → 400 Bad Request)
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

// 3. Шари застосунку: Repository (MongoDB) → Service → DI/AutoMapper → JWT
builder.Services
    .AddMongo(builder.Configuration)
    .AddBusinessServices(builder.Configuration)
    .AddJwtAuth(builder.Configuration)
    .AddSwaggerWithJwt();

var app = builder.Build();

// 4. Початкові дані (адміністратор + демо-дані у Development)
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<DataSeeder>().SeedAsync();
}

// 5. Конвеєр обробки запитів
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

/// <summary>Потрібен для WebApplicationFactory в інтеграційних тестах.</summary>
public partial class Program;
