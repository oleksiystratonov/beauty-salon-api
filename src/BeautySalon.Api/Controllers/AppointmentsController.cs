using BeautySalon.Api.Dtos;
using BeautySalon.Api.Models;
using BeautySalon.Api.Services;
using BeautySalon.Api.Services.Receipts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeautySalon.Api.Controllers;

/// <summary>Записи та візити клієнтів: CRUD і три бізнес-задачі варіанта.</summary>
[ApiController]
[Route("api/appointments")]
[Authorize]
[Produces("application/json")]
public class AppointmentsController(
    IAppointmentService appointmentService,
    IVisitProcessingService visitService,
    ICheckoutService checkoutService,
    IReceiptService receiptService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<AppointmentResponseDto>>> GetAll() =>
        Ok(await appointmentService.GetAllAsync());

    [HttpGet("{id}")]
    public async Task<ActionResult<AppointmentResponseDto>> GetById(string id) =>
        Ok(await appointmentService.GetByIdAsync(id));

    /// <summary>Бізнес-задача 1: онлайн-запис на послугу до майстра (аванс 20%).</summary>
    [HttpPost("book")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AppointmentResponseDto>> Book([FromBody] BookAppointmentDto dto)
    {
        var visit = await appointmentService.BookAppointmentAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = visit.Id }, visit);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<AppointmentResponseDto>> Update(string id, [FromBody] UpdateAppointmentDto dto) =>
        Ok(await appointmentService.UpdateAsync(id, dto));

    [HttpDelete("{id}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(string id)
    {
        await appointmentService.DeleteAsync(id);
        return NoContent();
    }

    /// <summary>Бізнес-задача 2 (крок 1): клієнт прибув — візит переходить у InService.</summary>
    [HttpPost("{id}/start")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<AppointmentResponseDto>> Start(string id) =>
        Ok(await visitService.StartVisitAsync(id));

    /// <summary>Бізнес-задача 2 (крок 2): додати супутню послугу до чека візиту.</summary>
    [HttpPost("{id}/extra-services")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<AppointmentResponseDto>> AddExtraService(string id, [FromBody] AddExtraServiceDto dto) =>
        Ok(await visitService.AddExtraServiceAsync(id, dto));

    /// <summary>Бізнес-задача 2 (крок 3): списати матеріали та перевести у ServiceFinished.</summary>
    [HttpPost("{id}/finish")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<AppointmentResponseDto>> Finish(string id) =>
        Ok(await visitService.FinishServiceAsync(id));

    /// <summary>Бізнес-задача 3: розрахунок на касі (аванс, VIP-знижки, кешбек 3%).</summary>
    [HttpPost("{id}/checkout")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<CheckoutResultDto>> Checkout(string id, [FromBody] CheckoutDto dto) =>
        Ok(await checkoutService.CheckoutAsync(id, dto));

    /// <summary>Бізнес-задача 3: фіксація неявки (No-Show) — аванс списується як штраф на користь майстра.</summary>
    [HttpPost("{id}/no-show")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<NoShowResultDto>> NoShow(string id) =>
        Ok(await checkoutService.MarkNoShowAsync(id));

    /// <summary>Касовий звіт за період (виручка, середній чек, частка No-Show).</summary>
    [HttpGet("reports/revenue")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<RevenueSummaryDto>> Revenue([FromQuery] DateTime from, [FromQuery] DateTime to) =>
        Ok(await checkoutService.GetRevenueSummaryAsync(from, to));

    /// <summary>Майстер з найбільшою виручкою за період.</summary>
    [HttpGet("reports/top-stylist")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<TopStylistDto>> TopStylist([FromQuery] DateTime from, [FromQuery] DateTime to) =>
        Ok(await checkoutService.GetTopStylistAsync(from, to));

    /// <summary>ЛР8 (Flyweight): чек візиту, рядки якого використовують спільні легковаговики.</summary>
    [HttpGet("{id}/receipt")]
    public async Task<ActionResult<ReceiptDto>> Receipt(string id) =>
        Ok(await receiptService.BuildReceiptAsync(id));

    /// <summary>ЛР8 (Flyweight): чеки всіх оплачених візитів.</summary>
    [HttpGet("receipts")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<List<ReceiptDto>>> Receipts() =>
        Ok(await receiptService.BuildAllReceiptsAsync());

    /// <summary>ЛР8 (Flyweight): статистика пулу легковаговиків.</summary>
    [HttpGet("receipts/flyweight-stats")]
    [Authorize(Roles = Roles.Admin)]
    public ActionResult<FlyweightStatsDto> FlyweightStats() => Ok(receiptService.GetStats());
}
