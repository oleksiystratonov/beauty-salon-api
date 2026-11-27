using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace BeautySalon.Api.Models;

/// <summary>Візит / запис клієнта на процедуру до майстра.</summary>
public class AppointmentVisit : IEntity
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonRepresentation(BsonType.ObjectId)]
    public string ClientId { get; set; } = string.Empty;

    [BsonRepresentation(BsonType.ObjectId)]
    public string StylistId { get; set; } = string.Empty;

    [BsonRepresentation(BsonType.ObjectId)]
    public string ServiceId { get; set; } = string.Empty;

    public string ServiceName { get; set; } = string.Empty;

    /// <summary>Початок та кінець заброньованого слота (UTC).</summary>
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }

    public decimal BasePrice { get; set; }
    public decimal DepositAmount { get; set; }
    public VisitStatus Status { get; set; } = VisitStatus.Booked;
    public string? Notes { get; set; }

    /// <summary>Супутні послуги, додані під час візиту.</summary>
    public List<VisitServiceLine> ExtraServices { get; set; } = new();

    /// <summary>Списані зі складу матеріали.</summary>
    public List<UsedMaterial> UsedMaterials { get; set; } = new();

    // Касові показники
    public decimal HomeCosmeticsAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal AmountToPay { get; set; }
    public decimal CashbackPoints { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public DateTime? PaidAt { get; set; }

    /// <summary>Сума за всі надані послуги (основна + супутні).</summary>
    public decimal ServicesTotal => BasePrice + ExtraServices.Sum(s => s.Price);
}

public class VisitServiceLine
{
    [BsonRepresentation(BsonType.ObjectId)]
    public string ServiceId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
}

public class UsedMaterial
{
    [BsonRepresentation(BsonType.ObjectId)]
    public string MaterialId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public double Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
}
