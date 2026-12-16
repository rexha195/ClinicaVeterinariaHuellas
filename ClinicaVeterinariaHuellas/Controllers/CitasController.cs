using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using ClinicaVeterinariaHuellas.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ClinicaVeterinariaHuellas.Controllers;

public class CitasController(
    ICurrentProfileService profileService,
    ICitaRepository repository,
    IPacienteRepository pacienteRepository,
    IUsuarioRepository usuarioRepository) : BaseMvcController(profileService)
{
    public async Task<IActionResult> Index(int? pacienteId = null, int? veterinarioId = null, string? estado = null)
    {
        var profile = await LoadProfileContextAsync();
        await LoadFiltersAsync(pacienteId, veterinarioId);

        ViewBag.Estado = estado;
        ViewBag.CanManage = profile.PuedeGestionarCitas;
        var items = await repository.ListAgendaAsync(pacienteId, veterinarioId, estado);
        return View(items);
    }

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

        TempData["SuccessMessage"] = $"Cita {result.Data!.CitaCodigo} programada para {result.Data.PacienteNombre}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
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
            return AccessDeniedView(profile, "Cambio de Estado de Cita", "ADMINISTRADOR, RECEPCION o VETERINARIO");
        }

        var result = await repository.CambiarEstadoAsync(id, nuevoEstado);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
        }
        else
        {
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
