using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace BeautySalon.Api.Models;

/// <summary>Клієнт салону з програмою лояльності.</summary>
public class Client : IEntity
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    /// <summary>Наявність накопичувальної картки «VIP Client».</summary>
    public bool HasVipCard { get; set; }

    /// <summary>Накопичені бонусні бали (кешбек 3%).</summary>
    public decimal BonusPoints { get; set; }
}
