using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaVeterinariaHuellas.Controllers.Api;

[Route("api/pacientes")]
public class PacientesApiController(IPacienteRepository repository) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Roles = "ADMINISTRADOR,VETERINARIO,RECEPCION,READONLY")]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search = null,
        [FromQuery] bool? activo = null,
        [FromQuery] int? propietarioId = null)
    {
        var items = await repository.ListAsync(search, activo, propietarioId);
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "ADMINISTRADOR,VETERINARIO,RECEPCION,READONLY")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await repository.GetByIdAsync(id);
        return item is null ? NotFound(new { error = $"No se encontró el paciente #{id}." }) : Ok(item);
    }

    [HttpPost]
    [ApiWriteAuthorize("ADMINISTRADOR,RECEPCION")]
    public async Task<IActionResult> Create([FromBody] PacienteFormModel model)
    {
        var result = await repository.CreateAsync(model);
        if (!result.Success)
        {
            return MapError(result);
        }
        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
    }

    [HttpPut("{id:int}")]
    [ApiWriteAuthorize("ADMINISTRADOR,RECEPCION")]
    public async Task<IActionResult> Update(int id, [FromBody] PacienteFormModel model)
    {
        var result = await repository.UpdateAsync(id, model);
        return result.Success ? Ok(result.Data) : MapError(result);
    }

    [HttpDelete("{id:int}")]
    [ApiWriteAuthorize("ADMINISTRADOR,RECEPCION")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await repository.SetActivoAsync(id, false);
        return result.Success ? Ok(result.Data) : MapError(result);
    }
}
