using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace BeautySalon.Api.Models;

/// <summary>Майстер / косметолог салону.</summary>
public class Stylist : IEntity
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public double Rating { get; set; } = 5.0;
    public bool IsActive { get; set; } = true;

    /// <summary>Ідентифікатори послуг прейскуранта, які надає майстер (зв'язок N:M).</summary>
    [BsonRepresentation(BsonType.ObjectId)]
    public List<string> ServiceIds { get; set; } = new();

    /// <summary>Робочі дні тижня за графіком.</summary>
    public List<DayOfWeek> WorkingDays { get; set; } = new();

    /// <summary>Окремі вихідні / лікарняні дати.</summary>
    public List<DateTime> DaysOff { get; set; } = new();

    public int WorkStartHour { get; set; } = 9;
    public int WorkEndHour { get; set; } = 20;

    /// <summary>Штрафні кошти (утримані аванси No-Show), нараховані на користь майстра.</summary>
    public decimal PenaltyEarnings { get; set; }

    /// <summary>Чи активний майстер у графіку на вказаний день.</summary>
    public bool IsWorkingDay(DateTime date) =>
        IsActive
        && WorkingDays.Contains(date.DayOfWeek)
        && !DaysOff.Any(d => d.Date == date.Date);
}
