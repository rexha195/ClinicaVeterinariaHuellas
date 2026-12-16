using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaVeterinariaHuellas.Controllers.Api;

[Route("api/expedientes")]
public class ExpedientesApiController(IExpedienteRepository repository) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int? pacienteId = null,
        [FromQuery] int? veterinarioId = null,
        [FromQuery] bool? cerrado = null)
    {
        var items = await repository.ListHistorialAsync(pacienteId, veterinarioId, cerrado);
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await repository.GetByIdAsync(id);
        return item is null ? NotFound(new { error = $"No se encontró el expediente clínico #{id}." }) : Ok(item);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] ExpedienteFormModel model)
    {
        var result = await repository.CreateAsync(model);
        if (!result.Success)
        {
            return MapError(result);
        }
        return CreatedAtAction(nameof(GetById), new { id = result.Data!.ExpedienteId }, result.Data);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] ExpedienteFormModel model)
    {
        var result = await repository.UpdateAsync(id, model);
        return result.Success ? Ok(result.Data) : MapError(result);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await repository.DeleteAsync(id);
        return result.Success ? Ok(new { deleted = true, id }) : MapError(result);
    }
}
