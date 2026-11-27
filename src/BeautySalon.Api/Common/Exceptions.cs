namespace BeautySalon.Api.Common;

/// <summary>Базовий бізнес-виняток із HTTP-кодом, у який він перетворюється.</summary>
public abstract class AppException(string message, int statusCode) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}

/// <summary>404 — потрібної сутності не існує.</summary>
public class NotFoundException(string message) : AppException(message, StatusCodes.Status404NotFound);

/// <summary>409 — операція суперечить стану сутності або бізнес-правилу.</summary>
public class BusinessRuleException(string message) : AppException(message, StatusCodes.Status409Conflict);

/// <summary>400 — вхідні дані некоректні.</summary>
public class BadRequestException(string message) : AppException(message, StatusCodes.Status400BadRequest);

/// <summary>401 — помилка автентифікації (невірні облікові дані / refresh token).</summary>
public class AuthException(string message) : AppException(message, StatusCodes.Status401Unauthorized);
