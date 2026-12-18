using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using ClinicaVeterinariaHuellas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ClinicaVeterinariaHuellas.Controllers;

[Authorize(Roles = "ADMINISTRADOR,VETERINARIO,RECEPCION,READONLY")]
public class CitasController(
    ICurrentProfileService profileService,
    ICitaRepository repository,
    IPacienteRepository pacienteRepository,
    IUsuarioRepository usuarioRepository,
    IReportesRealtimeNotifier notifier) : BaseMvcController(profileService)
{
    public async Task<IActionResult> Index(int? pacienteId = null, int? veterinarioId = null, string? estado = null)
    {
        var profile = await LoadProfileContextAsync();
        await LoadFiltersAsync(pacienteId, veterinarioId);

        ViewBag.Estado = estado;
        ViewBag.CanManage = profile.PuedeGestionarCitas;
        ViewBag.CanAttend = profile.EsVeterinario || profile.EsAdministrador;
        var items = await repository.ListAgendaAsync(pacienteId, veterinarioId, estado);
        return View(items);
    }

    [Authorize(Roles = "ADMINISTRADOR,RECEPCION")]
    public async Task<IActionResult> Create()
    {
        var profile = await LoadProfileContextAsync();
        if (!profile.PuedeGestionarCitas)
        {
            return AccessDeniedView(profile, "Agendar Cita", "ADMINISTRADOR, RECEPCION o VETERINARIO");
        }

        await LoadFormDropdownsAsync();
        return View(new CitaCreateModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "ADMINISTRADOR,RECEPCION")]
    public async Task<IActionResult> Create(CitaCreateModel model)
    {
        var profile = await LoadProfileContextAsync();
        if (!profile.PuedeGestionarCitas)
        {
            return AccessDeniedView(profile, "Agendar Cita", "ADMINISTRADOR, RECEPCION o VETERINARIO");
        }

        if (!ModelState.IsValid)
        {
            await LoadFormDropdownsAsync(model.PacienteId, model.VeterinarioId);
            return View(model);
        }

        var result = await repository.CreateAsync(model);
        if (!result.Success)
        {
            ApplyOperationError(result);
            await LoadFormDropdownsAsync(model.PacienteId, model.VeterinarioId);
            return View(model);
        }

        await notifier.NotifyChangedAsync(HttpContext.RequestAborted);
        TempData["SuccessMessage"] = $"Cita {result.Data!.CitaCodigo} programada para {result.Data.PacienteNombre}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "ADMINISTRADOR,VETERINARIO,RECEPCION")]
    public async Task<IActionResult> CambiarEstado(
        int id,
        string nuevoEstado,
        int? pacienteId = null,
        int? veterinarioId = null,
        string? estadoFiltro = null)
    {
        var profile = await LoadProfileContextAsync();
        if (!profile.PuedeGestionarCitas)
        {
            if (!profile.EsVeterinario && !profile.EsAdministrador)
            {
                return AccessDeniedView(profile, "Cambio de Estado de Cita", "ADMINISTRADOR, RECEPCION o VETERINARIO");
            }
        }

        var estadoSolicitado = nuevoEstado.Trim().ToUpperInvariant();
        if (profile.EsVeterinario && !profile.EsAdministrador && estadoSolicitado != "ATENDIDA")
        {
            return AccessDeniedView(profile, "Cambio de Estado de Cita", "VETERINARIO solo puede marcar citas como ATENDIDA");
        }

        if (profile.EsRecepcion && estadoSolicitado == "ATENDIDA")
        {
            return AccessDeniedView(profile, "Cambio de Estado de Cita", "ADMINISTRADOR o VETERINARIO");
        }

        var result = await repository.CambiarEstadoAsync(id, nuevoEstado);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
        }
        else
        {
            await notifier.NotifyChangedAsync(HttpContext.RequestAborted);
            TempData["SuccessMessage"] = $"Cita {result.Data!.CitaCodigo} actualizada a estado {result.Data.Estado}.";
        }

        return RedirectToAction(nameof(Index), new { pacienteId, veterinarioId, estado = estadoFiltro });
    }

    private async Task LoadFiltersAsync(int? pacienteId, int? veterinarioId)
    {
        var pacientes = await pacienteRepository.ListAsync();
        var veterinarios = await usuarioRepository.ListAsync(rol: "VETERINARIO");

        ViewBag.PacientesFiltro = new SelectList(
            pacientes.Select(p => new { p.Id, Display = $"{p.Codigo} - {p.Nombre} ({p.PropietarioNombre})" }),
            "Id",
            "Display",
            pacienteId);

        ViewBag.VeterinariosFiltro = new SelectList(
            veterinarios.Select(v => new { v.Id, Display = $"{v.Nombre} ({v.Codigo})" }),
            "Id",
            "Display",
            veterinarioId);
    }

    private async Task LoadFormDropdownsAsync(int? pacienteId = null, int? veterinarioId = null)
    {
        var pacientes = await pacienteRepository.ListAsync(activo: true);
        var veterinarios = await usuarioRepository.ListAsync(rol: "VETERINARIO", activo: true);

        ViewBag.Pacientes = new SelectList(
            pacientes.Select(p => new { p.Id, Display = $"{p.Codigo} - {p.Nombre} (Dueño: {p.PropietarioNombre})" }),
            "Id",
            "Display",
            pacienteId);

        ViewBag.Veterinarios = new SelectList(
            veterinarios.Select(v => new { v.Id, Display = $"{v.Nombre} ({v.Codigo})" }),
            "Id",
            "Display",
            veterinarioId);
    }
}
