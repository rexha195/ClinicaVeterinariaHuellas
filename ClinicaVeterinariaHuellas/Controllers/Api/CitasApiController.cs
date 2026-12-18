using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using ClinicaVeterinariaHuellas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaVeterinariaHuellas.Controllers.Api;

[Route("api/citas")]
public class CitasApiController(
    ICitaRepository repository,
    IReportesRealtimeNotifier notifier,
    IConfiguration configuration) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Roles = "ADMINISTRADOR,VETERINARIO,RECEPCION,READONLY")]
    public async Task<IActionResult> GetAll(
        [FromQuery] int? pacienteId = null,
        [FromQuery] int? veterinarioId = null,
        [FromQuery] string? estado = null)
    {
        var items = await repository.ListAgendaAsync(pacienteId, veterinarioId, estado);
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "ADMINISTRADOR,VETERINARIO,RECEPCION,READONLY")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await repository.GetAgendaByIdAsync(id);
        return item is null ? NotFound(new { error = $"No se encontró la cita #{id}." }) : Ok(item);
    }

    [HttpPost]
    [ApiWriteAuthorize("ADMINISTRADOR,RECEPCION")]
    public async Task<IActionResult> Create([FromBody] CitaCreateModel model)
    {
        var result = await repository.CreateAsync(model);
        if (!result.Success)
        {
            return MapError(result);
        }
        await notifier.NotifyChangedAsync(HttpContext.RequestAborted);
        return CreatedAtAction(nameof(GetById), new { id = result.Data!.CitaId }, result.Data);
    }

    [HttpPut("{id:int}")]
    [ApiWriteAuthorize("ADMINISTRADOR,RECEPCION")]
    public async Task<IActionResult> Update(int id, [FromBody] CitaUpdateModel model)
    {
        var role = GetEffectiveRole();
        if (role == "RECEPCION" && model.Estado.Trim().Equals("ATENDIDA", StringComparison.OrdinalIgnoreCase))
        {
            return Forbid();
        }

        var result = await repository.UpdateAsync(id, model);
        if (result.Success)
        {
            await notifier.NotifyChangedAsync(HttpContext.RequestAborted);
        }
        return result.Success ? Ok(result.Data) : MapError(result);
    }

    [HttpPut("{id:int}/estado")]
    [ApiWriteAuthorize("ADMINISTRADOR,VETERINARIO,RECEPCION")]
    public async Task<IActionResult> CambiarEstado(int id, [FromBody] CitaEstadoRequest request)
    {
        var role = GetEffectiveRole();
        role = role?.Trim().ToUpperInvariant();
        var requestedState = request.Estado.Trim().ToUpperInvariant();
        if (role == "VETERINARIO" && requestedState != "ATENDIDA" ||
            role == "RECEPCION" && requestedState == "ATENDIDA")
        {
            return Forbid();
        }

        var result = await repository.CambiarEstadoAsync(id, request.Estado);
        if (result.Success)
        {
            await notifier.NotifyChangedAsync(HttpContext.RequestAborted);
        }
        return result.Success ? Ok(result.Data) : MapError(result);
    }

    private string? GetEffectiveRole()
    {
        if (User.Identity?.IsAuthenticated == true &&
            (User.IsInRole("ADMINISTRADOR") || User.IsInRole("VETERINARIO") || User.IsInRole("RECEPCION")))
        {
            return User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
        }

        var role = HttpContext.Items["ApiKeyRole"] as string ?? configuration["Security:ApiKeyRole"];
        return role?.Trim().ToUpperInvariant();
    }

    [HttpDelete("{id:int}")]
    [ApiWriteAuthorize("ADMINISTRADOR,RECEPCION")]
    public async Task<IActionResult> Delete(int id)
    {
        // Baja lógica: cancelación de la cita (dispara P0001 -> 409 Conflict si ya estaba ATENDIDA)
        var result = await repository.CambiarEstadoAsync(id, "CANCELADA");
        if (result.Success)
        {
            await notifier.NotifyChangedAsync(HttpContext.RequestAborted);
        }
        return result.Success ? Ok(result.Data) : MapError(result);
    }
}
