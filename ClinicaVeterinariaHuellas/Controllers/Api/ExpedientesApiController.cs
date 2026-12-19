using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using ClinicaVeterinariaHuellas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaVeterinariaHuellas.Controllers.Api;

[Route("api/expedientes")]
public class ExpedientesApiController(
    IExpedienteRepository repository,
    IReportesRealtimeNotifier notifier) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Roles = "ADMINISTRADOR,VETERINARIO,RECEPCION,READONLY")]
    public async Task<IActionResult> GetAll(
        [FromQuery] int? pacienteId = null,
        [FromQuery] int? veterinarioId = null,
        [FromQuery] bool? cerrado = null)
    {
        var items = await repository.ListHistorialAsync(pacienteId, veterinarioId, cerrado);
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "ADMINISTRADOR,VETERINARIO,RECEPCION,READONLY")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await repository.GetByIdAsync(id);
        return item is null ? NotFound(new { error = $"No se encontró el expediente clínico #{id}." }) : Ok(item);
    }

    [HttpPost]
    [ApiWriteAuthorize("ADMINISTRADOR,VETERINARIO")]
    public async Task<IActionResult> Create([FromBody] ExpedienteFormModel model)
    {
        var result = await repository.CreateAsync(model);
        if (!result.Success)
        {
            return MapError(result);
        }
        await notifier.NotifyChangedAsync(HttpContext.RequestAborted);
        return CreatedAtAction(nameof(GetById), new { id = result.Data!.ExpedienteId }, result.Data);
    }

    [HttpPut("{id:int}")]
    [ApiWriteAuthorize("ADMINISTRADOR,VETERINARIO")]
    public async Task<IActionResult> Update(int id, [FromBody] ExpedienteFormModel model)
    {
        var result = await repository.UpdateAsync(id, model);
        if (result.Success)
        {
            await notifier.NotifyChangedAsync(HttpContext.RequestAborted);
        }
        return result.Success ? Ok(result.Data) : MapError(result);
    }

    [HttpDelete("{id:int}")]
    [ApiWriteAuthorize("ADMINISTRADOR")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await repository.DeleteAsync(id);
        return result.Success ? Ok(new { deleted = true, id }) : MapError(result);
    }
}
