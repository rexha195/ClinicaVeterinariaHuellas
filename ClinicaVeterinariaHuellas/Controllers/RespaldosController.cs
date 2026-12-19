using System.Security.Claims;
using System.Text.Json;
using ClinicaVeterinariaHuellas.Data;
using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicaVeterinariaHuellas.Controllers;

[Authorize(Roles = "ADMINISTRADOR")]
public sealed class RespaldosController(
    HuellasDbContext db,
    ICurrentProfileService profileService) : BaseMvcController(profileService)
{
    public async Task<IActionResult> Index()
    {
        await LoadProfileContextAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Descargar(CancellationToken cancellationToken)
    {
        var generatedAt = DateTimeOffset.UtcNow;
        var userId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
        db.AuditoriaEventos.Add(new AuditoriaEvento
        {
            TablaAfectada = "respaldos",
            Operacion = "INSERT",
            RegistroId = userId,
            Detalle = $"Respaldo JSON completo generado por usuario_id={userId} en {generatedAt:O}.",
            EjecutadoEn = generatedAt
        });
        await db.SaveChangesAsync(cancellationToken);

        var backup = new
        {
            GeneradoEnUtc = generatedAt,
            Usuarios = await db.Usuarios.AsNoTracking().ToListAsync(cancellationToken),
            Propietarios = await db.Propietarios.AsNoTracking().ToListAsync(cancellationToken),
            Pacientes = await db.Pacientes.AsNoTracking().ToListAsync(cancellationToken),
            Citas = await db.Citas.AsNoTracking().ToListAsync(cancellationToken),
            ExpedientesClinicos = await db.ExpedientesClinicos.AsNoTracking().ToListAsync(cancellationToken),
            AuditoriaEventos = await db.AuditoriaEventos.AsNoTracking().OrderBy(e => e.Id).ToListAsync(cancellationToken)
        };
        var json = JsonSerializer.SerializeToUtf8Bytes(backup, new JsonSerializerOptions { WriteIndented = true });
        return File(json, "application/json", $"clinica-veterinaria-{generatedAt:yyyyMMdd-HHmmss}.json");
    }
}
