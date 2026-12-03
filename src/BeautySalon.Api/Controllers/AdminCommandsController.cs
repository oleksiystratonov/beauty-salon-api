using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using BeautySalon.Api.Models;
using BeautySalon.Api.Services.Commands;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeautySalon.Api.Controllers;

public record ChangePriceRequest([Required] string ServiceId, decimal NewPrice);
public record CategoryPriceRequest(ServiceCategory Category, decimal Percent);
public record DayOffRequest([Required] string StylistId, DateTime Date);

/// <summary>
/// ЛР9 (Command): адміністративні дії з прейскурантом і графіком майстрів. Контролер (Client) лише створює
/// об'єкт-команду з параметрів запиту й передає його Invoker-у; виконання, журнал і Undo/Redo — у Invoker-і.
/// </summary>
[ApiController]
[Route("api/admin-commands")]
[Authorize(Roles = Roles.Admin)]
[Produces("application/json")]
public class AdminCommandsController(AdminCommandInvoker invoker) : ControllerBase
{
    private string CurrentUser => User.FindFirstValue(ClaimTypes.Email) ?? "невідомий";

    private Task<CommandHistoryEntry> Run(IAdminCommand command) =>
        invoker.ExecuteAsync(command, HttpContext.RequestServices, CurrentUser);

    /// <summary>Змінити ціну однієї послуги.</summary>
    [HttpPost("change-price")]
    public async Task<ActionResult<CommandHistoryEntry>> ChangePrice([FromBody] ChangePriceRequest r) =>
        Ok(await Run(new ChangeServicePriceCommand(r.ServiceId, r.NewPrice)));

    /// <summary>Знижка (від'ємний відсоток) або націнка на всі послуги категорії — макрокоманда.</summary>
    [HttpPost("category-price")]
    public async Task<ActionResult<CommandHistoryEntry>> CategoryPrice([FromBody] CategoryPriceRequest r) =>
        Ok(await Run(new CategoryPriceChangeCommand(r.Category, r.Percent)));

    /// <summary>Поставити майстру вихідний день.</summary>
    [HttpPost("day-off")]
    public async Task<ActionResult<CommandHistoryEntry>> DayOff([FromBody] DayOffRequest r) =>
        Ok(await Run(new StylistDayOffCommand(r.StylistId, r.Date)));

    /// <summary>Скасувати останню виконану дію.</summary>
    [HttpPost("undo")]
    public async Task<ActionResult<CommandHistoryEntry>> Undo() =>
        Ok(await invoker.UndoAsync(HttpContext.RequestServices));

    /// <summary>Повторити останню скасовану дію.</summary>
    [HttpPost("redo")]
    public async Task<ActionResult<CommandHistoryEntry>> Redo() =>
        Ok(await invoker.RedoAsync(HttpContext.RequestServices));

    /// <summary>Журнал команд (нові зверху).</summary>
    [HttpGet("history")]
    public ActionResult<IReadOnlyList<CommandHistoryEntry>> History() => Ok(invoker.History());
}
