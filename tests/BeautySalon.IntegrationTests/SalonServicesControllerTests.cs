using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using BeautySalon.Api.Dtos;
using BeautySalon.Api.Models;
using BeautySalon.Api.Settings;
using MongoDB.Bson;
using MongoDB.Driver;

namespace BeautySalon.IntegrationTests;

/// <summary>
/// Інтеграційні тести SalonServicesController: HttpClient → Controller → Service → Repository → MongoDB (Mongo2Go).
/// Перед кожним тестом колекції очищуються та заповнюються фіксованим набором даних.
/// </summary>
public class SalonServicesControllerTests(SalonApiFactory factory) : IClassFixture<SalonApiFactory>, IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _client = factory.CreateClient();
    private IMongoCollection<SalonService> Services => factory.Database.GetCollection<SalonService>(CollectionNames.SalonServices);
    private IMongoCollection<Material> Materials => factory.Database.GetCollection<Material>(CollectionNames.Materials);

    private Material _dye = null!;
    private SalonService _haircut = null!;
    private SalonService _coloring = null!;

    // ---------- Ізоляція: ініціалізація даних перед кожним тестом ----------
    public async Task InitializeAsync()
    {
        await factory.Database.DropCollectionAsync(CollectionNames.SalonServices);
        await factory.Database.DropCollectionAsync(CollectionNames.Materials);

        _dye = new Material { Name = "Фарба для волосся", Unit = "мл", QuantityInStock = 1000 };
        await Materials.InsertOneAsync(_dye);

        _haircut = new SalonService { Name = "Жіноча стрижка", Category = ServiceCategory.Hair, Price = 650, DurationMinutes = 60 };
        _coloring = new SalonService
        {
            Name = "Складне фарбування", Category = ServiceCategory.Hair, Price = 2400, DurationMinutes = 90,
            Materials = { new MaterialNorm { MaterialId = _dye.Id!, Quantity = 60 } }
        };
        await Services.InsertManyAsync(new[] { _haircut, _coloring });

        var token = await LoginAsync(SalonApiFactory.AdminEmail, SalonApiFactory.AdminPassword);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<string> LoginAsync(string email, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginDto { Email = email, Password = password });
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>(Json);
        return auth!.AccessToken;
    }

    private static CreateSalonServiceDto NewService(string? materialId = null) => new()
    {
        Name = "Ламінування вій", Category = ServiceCategory.Makeup, Price = 700, DurationMinutes = 45,
        Materials = materialId is null ? new() : new() { new MaterialNormDto { MaterialId = materialId, Quantity = 2 } }
    };

    // ---------- GET ----------

    [Fact]
    public async Task GetAll_SeededData_Returns200WithAllServices()
    {
        var response = await _client.GetAsync("/api/salon-services");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var list = await response.Content.ReadFromJsonAsync<List<SalonServiceResponseDto>>(Json);
        Assert.Equal(2, list!.Count);
        Assert.Contains(list, s => s.Name == "Складне фарбування" && s.Materials.Count == 1);
    }

    [Fact]
    public async Task GetById_ExistingService_Returns200()
    {
        var response = await _client.GetAsync($"/api/salon-services/{_coloring.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<SalonServiceResponseDto>(Json);
        Assert.Equal(_coloring.Id, dto!.Id);
        Assert.Equal(2400m, dto.Price);
        Assert.Equal(ServiceCategory.Hair, dto.Category);
    }

    [Theory]
    [InlineData("6650aa00aa00aa00aa00ffff")] // коректний, але відсутній ObjectId
    [InlineData("not-an-object-id")]         // некоректний формат
    public async Task GetById_MissingService_Returns404(string id)
    {
        var response = await _client.GetAsync($"/api/salon-services/{id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_WithoutToken_Returns401()
    {
        _client.DefaultRequestHeaders.Authorization = null;

        var response = await _client.GetAsync("/api/salon-services");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ---------- POST ----------

    [Fact]
    public async Task Create_ValidService_Returns201AndPersistsDocument()
    {
        var response = await _client.PostAsJsonAsync("/api/salon-services", NewService(_dye.Id), Json);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var created = await response.Content.ReadFromJsonAsync<SalonServiceResponseDto>(Json);

        // Перевірка фактичного збереження в MongoDB
        var doc = await Services.Find(Builders<SalonService>.Filter.Eq("_id", ObjectId.Parse(created!.Id))).FirstOrDefaultAsync();
        Assert.NotNull(doc);
        Assert.Equal("Ламінування вій", doc.Name);
        Assert.Equal(3, await Services.CountDocumentsAsync(FilterDefinition<SalonService>.Empty));
    }

    [Fact]
    public async Task Create_InvalidData_Returns400AndNothingSaved()
    {
        var dto = NewService();
        dto.Name = "X";
        dto.Price = 0;
        dto.DurationMinutes = 1;

        var response = await _client.PostAsJsonAsync("/api/salon-services", dto, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Price", body);
        Assert.Contains("DurationMinutes", body);
        Assert.Equal(2, await Services.CountDocumentsAsync(FilterDefinition<SalonService>.Empty));
    }

    [Fact]
    public async Task Create_UnknownMaterial_Returns404()
    {
        var response = await _client.PostAsJsonAsync("/api/salon-services", NewService("6650aa00aa00aa00aa00eeee"), Json);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(2, await Services.CountDocumentsAsync(FilterDefinition<SalonService>.Empty));
    }

    [Fact]
    public async Task Create_AsRegularUser_Returns403()
    {
        await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterDto { Email = "client@example.com", FullName = "Тестовий Клієнт", Password = "Client12345" });
        var userToken = await LoginAsync("client@example.com", "Client12345");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", userToken);

        var response = await _client.PostAsJsonAsync("/api/salon-services", NewService(), Json);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // ---------- PUT ----------

    [Fact]
    public async Task Update_ExistingService_Returns200AndUpdatesDocument()
    {
        var dto = new UpdateSalonServiceDto
        {
            Name = "Жіноча стрижка + укладка", Category = ServiceCategory.Hair, Price = 800, DurationMinutes = 75
        };

        var response = await _client.PutAsJsonAsync($"/api/salon-services/{_haircut.Id}", dto, Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var doc = await Services.Find(s => s.Id == _haircut.Id).FirstAsync();
        Assert.Equal(800m, doc.Price);
        Assert.Equal(75, doc.DurationMinutes);
    }

    [Fact]
    public async Task Update_MissingService_Returns404()
    {
        var dto = new UpdateSalonServiceDto { Name = "Нова послуга", Category = ServiceCategory.Spa, Price = 500, DurationMinutes = 30 };

        var response = await _client.PutAsJsonAsync("/api/salon-services/6650aa00aa00aa00aa00ffff", dto, Json);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_InvalidPrice_Returns400AndDocumentUnchanged()
    {
        var dto = new UpdateSalonServiceDto { Name = "Жіноча стрижка", Category = ServiceCategory.Hair, Price = -5, DurationMinutes = 60 };

        var response = await _client.PutAsJsonAsync($"/api/salon-services/{_haircut.Id}", dto, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var doc = await Services.Find(s => s.Id == _haircut.Id).FirstAsync();
        Assert.Equal(650m, doc.Price);
    }

    // ---------- DELETE ----------

    [Fact]
    public async Task Delete_ExistingService_Returns204AndRemovesDocument()
    {
        var response = await _client.DeleteAsync($"/api/salon-services/{_haircut.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(0, await Services.CountDocumentsAsync(s => s.Id == _haircut.Id));
        Assert.Equal(1, await Services.CountDocumentsAsync(FilterDefinition<SalonService>.Empty));
    }

    [Fact]
    public async Task Delete_MissingService_Returns404()
    {
        var response = await _client.DeleteAsync("/api/salon-services/6650aa00aa00aa00aa00ffff");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(2, await Services.CountDocumentsAsync(FilterDefinition<SalonService>.Empty));
    }
}
