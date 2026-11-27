using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace BeautySalon.Api.Models;

/// <summary>Процедура / послуга прейскуранта салону.</summary>
public class SalonService : IEntity
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string Name { get; set; } = string.Empty;
    public ServiceCategory Category { get; set; }
    public decimal Price { get; set; }

    /// <summary>Регламентна тривалість процедури у хвилинах (визначає довжину слота).</summary>
    public int DurationMinutes { get; set; }

    /// <summary>Супутня послуга (маска, миття голови), що додається лише під час візиту.</summary>
    public bool IsAddon { get; set; }

    /// <summary>Норми витрат професійних матеріалів на одну процедуру.</summary>
    public List<MaterialNorm> Materials { get; set; } = new();
}

/// <summary>Норма витрати матеріалу на процедуру.</summary>
public class MaterialNorm
{
    [BsonRepresentation(BsonType.ObjectId)]
    public string MaterialId { get; set; } = string.Empty;
    public double Quantity { get; set; }
}
