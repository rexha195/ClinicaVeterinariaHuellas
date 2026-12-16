using System.Diagnostics;
using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using ClinicaVeterinariaHuellas.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaVeterinariaHuellas.Controllers;

public class HomeController(
    ICurrentProfileService profileService,
    IAuditoriaRepository auditoriaRepository,
    IHealthRepository healthRepository) : BaseMvcController(profileService)
{
    public async Task<IActionResult> Index()
    {
        await LoadProfileContextAsync();
        var summary = await auditoriaRepository.GetDashboardSummaryAsync();
        var (healthy, message) = await healthRepository.CheckDatabaseConnectionAsync();
        ViewBag.DbHealthy = healthy;
        ViewBag.DbMessage = message;
        return View(summary);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> Error()
    {
        await LoadProfileContextAsync();
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
