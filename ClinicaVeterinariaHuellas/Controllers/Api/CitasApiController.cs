using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaVeterinariaHuellas.Controllers.Api;

[Route("api/citas")]
public class CitasApiController(ICitaRepository repository) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int? pacienteId = null,
        [FromQuery] int? veterinarioId = null,
        [FromQuery] string? estado = null)
    {
        var items = await repository.ListAgendaAsync(pacienteId, veterinarioId, estado);
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await repository.GetAgendaByIdAsync(id);
        return item is null ? NotFound(new { error = $"No se encontró la cita #{id}." }) : Ok(item);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CitaCreateModel model)
    {
        var result = await repository.CreateAsync(model);
        if (!result.Success)
        {
            return MapError(result);
        }
        return CreatedAtAction(nameof(GetById), new { id = result.Data!.CitaId }, result.Data);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] CitaUpdateModel model)
    {
        var result = await repository.UpdateAsync(id, model);
        return result.Success ? Ok(result.Data) : MapError(result);
    }

    [HttpPut("{id:int}/estado")]
    public async Task<IActionResult> CambiarEstado(int id, [FromBody] CitaEstadoRequest request)
    {
        var result = await repository.CambiarEstadoAsync(id, request.Estado);
        return result.Success ? Ok(result.Data) : MapError(result);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        // Baja lógica: cancelación de la cita (dispara P0001 -> 409 Conflict si ya estaba ATENDIDA)
        var result = await repository.CambiarEstadoAsync(id, "CANCELADA");
        return result.Success ? Ok(result.Data) : MapError(result);
    }
}
