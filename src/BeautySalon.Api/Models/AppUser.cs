using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace BeautySalon.Api.Models;

/// <summary>Обліковий запис користувача API (автентифікація JWT).</summary>
public class AppUser : IEntity
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;

    /// <summary>Хеш пароля PBKDF2 (сіль + хеш), відкритий пароль не зберігається.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    public string Role { get; set; } = Roles.User;

    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
