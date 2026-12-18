using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaVeterinariaHuellas.Controllers.Api;

[Route("api/usuarios")]
public class UsuariosApiController(IUsuarioRepository repository) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Roles = "ADMINISTRADOR")]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search = null,
        [FromQuery] string? rol = null,
        [FromQuery] bool? activo = null)
    {
        var items = await repository.ListAsync(search, rol, activo);
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "ADMINISTRADOR")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await repository.GetByIdAsync(id);
        return item is null ? NotFound(new { error = $"No se encontró el usuario #{id}." }) : Ok(item);
    }

    [HttpPost]
    [ApiWriteAuthorize("ADMINISTRADOR")]
    public async Task<IActionResult> Create([FromBody] UsuarioFormModel model)
    {
        var result = await repository.CreateAsync(model);
        if (!result.Success)
        {
            return MapError(result);
        }
        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
    }

    [HttpPut("{id:int}")]
    [ApiWriteAuthorize("ADMINISTRADOR")]
    public async Task<IActionResult> Update(int id, [FromBody] UsuarioFormModel model)
    {
        var result = await repository.UpdateAsync(id, model);
        return result.Success ? Ok(result.Data) : MapError(result);
    }

    [HttpDelete("{id:int}")]
    [ApiWriteAuthorize("ADMINISTRADOR")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await repository.SetActivoAsync(id, false);
        return result.Success ? Ok(result.Data) : MapError(result);
    }
}
