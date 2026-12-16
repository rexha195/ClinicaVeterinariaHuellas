using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using ClinicaVeterinariaHuellas.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaVeterinariaHuellas.Controllers;

public class AuditoriaController(
    ICurrentProfileService profileService,
    IAuditoriaRepository repository) : BaseMvcController(profileService)
{
    public async Task<IActionResult> Index(string? tabla = null, string? operacion = null)
    {
        var profile = await LoadProfileContextAsync();
        if (!profile.PuedeVerAuditoria)
        {
            return AccessDeniedView(profile, "Auditoría de Eventos", "ADMINISTRADOR");
        }

        ViewBag.Tabla = tabla;
        ViewBag.Operacion = operacion;
        var eventos = await repository.ListAsync(tabla, operacion);
        return View(eventos);
    }
}
