using Microsoft.AspNetCore.Mvc;

namespace BeautySalon.Api.Common;

/// <summary>
/// Перетворює бізнес-винятки сервісного шару на HTTP-відповіді у форматі ProblemDetails.
/// Завдяки цьому контролери не містять try/catch.
/// </summary>
public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (AppException ex)
        {
            await WriteProblemAsync(context, ex.StatusCode, ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Необроблена помилка");
            await WriteProblemAsync(context, StatusCodes.Status500InternalServerError, "Внутрішня помилка сервера");
        }
    }

    private static Task WriteProblemAsync(HttpContext context, int status, string detail)
    {
        var problem = new ProblemDetails
        {
            Status = status,
            Title = status switch
            {
                400 => "Bad Request",
                401 => "Unauthorized",
                404 => "Not Found",
                409 => "Conflict",
                _ => "Server Error"
            },
            Detail = detail,
            Instance = context.Request.Path
        };
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(problem);
    }
}
