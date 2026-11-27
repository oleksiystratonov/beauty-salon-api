using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace BeautySalon.Api.Models;

/// <summary>Професійний косметичний матеріал на складі салону (фарба, сироватка, масло).</summary>
public class Material : IEntity
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Unit { get; set; } = "мл";
    public double QuantityInStock { get; set; }
}
