using System.Text.Json;
using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using ClinicaVeterinariaHuellas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ClinicaVeterinariaHuellas.Controllers;

[Authorize(Roles = "ADMINISTRADOR,VETERINARIO,RECEPCION,READONLY")]
public class ExpedientesController(
    ICurrentProfileService profileService,
    IExpedienteRepository repository,
    ICitaRepository citaRepository,
    IPacienteRepository pacienteRepository,
    IUsuarioRepository usuarioRepository,
    IReportesRealtimeNotifier notifier) : BaseMvcController(profileService)
{
    public async Task<IActionResult> Index(int? pacienteId = null, int? veterinarioId = null, bool? cerrado = null)
    {
        var profile = await LoadProfileContextAsync();
        await LoadFiltersAsync(pacienteId, veterinarioId);

        ViewBag.Cerrado = cerrado;
        ViewBag.CanManage = profile.PuedeGestionarExpedientes;
        var items = await repository.ListHistorialAsync(pacienteId, veterinarioId, cerrado);
        return View(items);
    }

    [Authorize(Roles = "ADMINISTRADOR,VETERINARIO")]
    public async Task<IActionResult> Create(int? citaId = null)
    {
        var profile = await LoadProfileContextAsync();
        if (!profile.PuedeGestionarExpedientes)
        {
            return AccessDeniedView(profile, "Registro de Expedientes Clínicos", "ADMINISTRADOR o VETERINARIO");
        }

        await LoadCitasDisponiblesAsync(citaId);
        return View(new ExpedienteFormModel { CitaId = citaId ?? 0 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "ADMINISTRADOR,VETERINARIO")]
    public async Task<IActionResult> Create(ExpedienteFormModel model)
    {
        var profile = await LoadProfileContextAsync();
        if (!profile.PuedeGestionarExpedientes)
        {
            return AccessDeniedView(profile, "Registro de Expedientes Clínicos", "ADMINISTRADOR o VETERINARIO");
        }

        if (!ModelState.IsValid)
        {
            await LoadCitasDisponiblesAsync(model.CitaId);
            return View(model);
        }

        var result = await repository.CreateAsync(model);
        if (!result.Success)
        {
            ApplyOperationError(result);
            await LoadCitasDisponiblesAsync(model.CitaId);
            return View(model);
        }

        await notifier.NotifyChangedAsync(HttpContext.RequestAborted);
        TempData["SuccessMessage"] = $"Expediente clínico #{result.Data!.ExpedienteId} registrado para {result.Data.PacienteNombre}.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "ADMINISTRADOR,VETERINARIO")]
    public async Task<IActionResult> Edit(int id)
    {
        var profile = await LoadProfileContextAsync();
        if (!profile.PuedeGestionarExpedientes)
        {
            return AccessDeniedView(profile, "Edición de Expedientes Clínicos", "ADMINISTRADOR o VETERINARIO");
        }

        var item = await repository.GetByIdAsync(id);
        if (item is null)
        {
            TempData["ErrorMessage"] = $"No se encontró el expediente clínico #{id}.";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.ExpedienteResumen = item;
        return View(new ExpedienteFormModel
        {
            Id = item.ExpedienteId,
            CitaId = item.CitaId,
            PacienteId = item.PacienteId,
            VeterinarioId = item.VeterinarioId,
            Diagnostico = item.Diagnostico,
            Tratamiento = item.Tratamiento,
            SignosVitales = PrettyPrintJson(item.SignosVitales),
            Cerrado = item.Cerrado
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "ADMINISTRADOR,VETERINARIO")]
    public async Task<IActionResult> Edit(int id, ExpedienteFormModel model)
    {
        var profile = await LoadProfileContextAsync();
        if (!profile.PuedeGestionarExpedientes)
        {
            return AccessDeniedView(profile, "Edición de Expedientes Clínicos", "ADMINISTRADOR o VETERINARIO");
        }

        model.Id = id;
        var current = await repository.GetByIdAsync(id);
        ViewBag.ExpedienteResumen = current;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await repository.UpdateAsync(id, model);
        if (!result.Success)
        {
            ApplyOperationError(result);
            return View(model);
        }

        await notifier.NotifyChangedAsync(HttpContext.RequestAborted);
        TempData["SuccessMessage"] = result.Data!.Cerrado
            ? $"Expediente #{id} guardado y cerrado definitivamente."
            : $"Expediente #{id} actualizado.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadFiltersAsync(int? pacienteId, int? veterinarioId)
    {
        var pacientes = await pacienteRepository.ListAsync();
        var veterinarios = await usuarioRepository.ListAsync(rol: "VETERINARIO");

        ViewBag.PacientesFiltro = new SelectList(
            pacientes.Select(p => new { p.Id, Display = $"{p.Codigo} - {p.Nombre}" }),
            "Id",
            "Display",
            pacienteId);

        ViewBag.VeterinariosFiltro = new SelectList(
            veterinarios.Select(v => new { v.Id, Display = v.Nombre }),
            "Id",
            "Display",
            veterinarioId);
    }

    private async Task LoadCitasDisponiblesAsync(int? selectedCitaId)
    {
        var citas = await citaRepository.ListCitasSinExpedienteAsync();
        ViewBag.CitasDisponibles = new SelectList(
            citas.Select(c => new
            {
                Id = c.CitaId,
                Display = $"{c.CitaCodigo} - {c.PacienteNombre} ({c.VeterinarioNombre}) [{c.EstadoLegible}]"
            }),
            "Id",
            "Display",
            selectedCitaId);
    }

    private static string PrettyPrintJson(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return JsonSerializer.Serialize(doc.RootElement, new JsonSerializerOptions { WriteIndented = true });
        }
        catch
        {
            return json;
        }
    }
}
