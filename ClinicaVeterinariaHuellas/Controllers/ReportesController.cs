using ClinicaVeterinariaHuellas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaVeterinariaHuellas.Controllers;

[Authorize(Roles = "ADMINISTRADOR,VETERINARIO,RECEPCION,READONLY")]
public sealed class ReportesController(
    IReportesService reportesService,
    ICurrentProfileService profileService) : BaseMvcController(profileService)
{
    public async Task<IActionResult> Index()
    {
        await LoadProfileContextAsync();
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Datos(CancellationToken cancellationToken) =>
        Ok(await reportesService.GetDataAsync(cancellationToken));
}
