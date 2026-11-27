using BeautySalon.Api.Dtos;
using BeautySalon.Api.Models;
using BeautySalon.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeautySalon.Api.Controllers;

/// <summary>
/// Базовий CRUD-контролер. Лише приймає DTO, викликає сервіс та формує HTTP-відповідь.
/// Читання — будь-який автентифікований користувач, зміни — лише Admin.
/// </summary>
[ApiController]
[Authorize]
[Produces("application/json")]
public abstract class CrudControllerBase<TCreate, TUpdate, TResponse>(ICrudService<TCreate, TUpdate, TResponse> service)
    : ControllerBase
    where TResponse : IHasId
{
    [HttpGet]
    public async Task<ActionResult<List<TResponse>>> GetAll() => Ok(await service.GetAllAsync());

    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TResponse>> GetById(string id) => Ok(await service.GetByIdAsync(id));

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TResponse>> Create([FromBody] TCreate dto)
    {
        var created = await service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TResponse>> Update(string id, [FromBody] TUpdate dto) =>
        Ok(await service.UpdateAsync(id, dto));

    [HttpDelete("{id}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(string id)
    {
        await service.DeleteAsync(id);
        return NoContent();
    }
}

[Route("api/stylists")]
public class StylistsController(IStylistService service)
    : CrudControllerBase<CreateStylistDto, UpdateStylistDto, StylistResponseDto>(service);

[Route("api/salon-services")]
public class SalonServicesController(ISalonServiceCatalog service)
    : CrudControllerBase<CreateSalonServiceDto, UpdateSalonServiceDto, SalonServiceResponseDto>(service);

[Route("api/materials")]
public class MaterialsController(IMaterialService service)
    : CrudControllerBase<CreateMaterialDto, UpdateMaterialDto, MaterialResponseDto>(service);

[Route("api/clients")]
public class ClientsController(IClientService service)
    : CrudControllerBase<CreateClientDto, UpdateClientDto, ClientResponseDto>(service);
