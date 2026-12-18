using System.Diagnostics;
using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using ClinicaVeterinariaHuellas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaVeterinariaHuellas.Controllers;

public class HomeController(
    ICurrentProfileService profileService,
    IAuditoriaRepository auditoriaRepository,
    IHealthRepository healthRepository) : BaseMvcController(profileService)
{
    [Authorize(Roles = "ADMINISTRADOR,VETERINARIO,RECEPCION,READONLY")]
    public async Task<IActionResult> Index()
    {
        var profile = await LoadProfileContextAsync();
        ViewBag.CanManageAppointments = profile.PuedeGestionarCitas;
        ViewBag.CanViewAudit = profile.EsAdministrador;
        var summary = await auditoriaRepository.GetDashboardSummaryAsync();
        if (!profile.EsAdministrador)
        {
            summary.TotalEventosAuditoria = 0;
            summary.UltimosEventos.Clear();
        }
        var (healthy, message) = await healthRepository.CheckDatabaseConnectionAsync();
        ViewBag.DbHealthy = healthy;
        ViewBag.DbMessage = message;
        return View(summary);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
