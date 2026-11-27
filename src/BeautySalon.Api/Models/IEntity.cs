namespace BeautySalon.Api.Models;

/// <summary>Спільний контракт документа MongoDB з рядковим ідентифікатором ObjectId.</summary>
public interface IEntity
{
    string? Id { get; set; }
}
