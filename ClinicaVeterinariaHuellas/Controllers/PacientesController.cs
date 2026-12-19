using System.Text.Json;
using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using ClinicaVeterinariaHuellas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ClinicaVeterinariaHuellas.Controllers;

[Authorize(Roles = "ADMINISTRADOR,VETERINARIO,RECEPCION,READONLY")]
public class PacientesController(
    ICurrentProfileService profileService,
    IPacienteRepository repository,
    IPropietarioRepository propietarioRepository) : BaseMvcController(profileService)
{
    public async Task<IActionResult> Index(string? search = null, string estado = "activos")
    {
        var profile = await LoadProfileContextAsync();
        bool? filtroActivo = estado switch
        {
            "inactivos" => false,
            "todos" => null,
            _ => true
        };

        ViewBag.Search = search;
        ViewBag.Estado = estado;
        ViewBag.CanEdit = profile.PuedeGestionarPacientes;
        var items = await repository.ListAsync(search, filtroActivo);
        return View(items);
    }

    [Authorize(Roles = "ADMINISTRADOR,RECEPCION")]
    public async Task<IActionResult> Create()
    {
        var profile = await LoadProfileContextAsync();
        if (!profile.PuedeGestionarPacientes)
        {
            return AccessDeniedView(profile, "Registro de Pacientes", "ADMINISTRADOR, VETERINARIO o RECEPCION");
        }

        await LoadPropietariosDropdownAsync();
        return View(new PacienteFormModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "ADMINISTRADOR,RECEPCION")]
    public async Task<IActionResult> Create(PacienteFormModel model)
    {
        var profile = await LoadProfileContextAsync();
        if (!profile.PuedeGestionarPacientes)
        {
            return AccessDeniedView(profile, "Registro de Pacientes", "ADMINISTRADOR, VETERINARIO o RECEPCION");
        }

        if (!ModelState.IsValid)
        {
            await LoadPropietariosDropdownAsync(model.PropietarioId);
            return View(model);
        }

        var result = await repository.CreateAsync(model);
        if (!result.Success)
        {
            ApplyOperationError(result);
            await LoadPropietariosDropdownAsync(model.PropietarioId);
            return View(model);
        }

        TempData["SuccessMessage"] = $"Paciente '{result.Data!.Nombre}' ({result.Data.Codigo}) registrado.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "ADMINISTRADOR,RECEPCION")]
    public async Task<IActionResult> Edit(int id)
    {
        var profile = await LoadProfileContextAsync();
        if (!profile.PuedeGestionarPacientes)
        {
            return AccessDeniedView(profile, "Edición de Pacientes", "ADMINISTRADOR, VETERINARIO o RECEPCION");
        }

        var item = await repository.GetByIdAsync(id);
        if (item is null)
        {
            TempData["ErrorMessage"] = $"No se encontró el paciente #{id}.";
            return RedirectToAction(nameof(Index));
        }

        await LoadPropietariosDropdownAsync(item.PropietarioId);
        return View(new PacienteFormModel
        {
            Id = item.Id,
            Codigo = item.Codigo,
            PropietarioId = item.PropietarioId,
            Nombre = item.Nombre,
            Especie = item.Especie,
            Raza = item.Raza,
            Sexo = item.Sexo,
            PesoKg = item.PesoKg,
            FichaExtra = PrettyPrintJson(item.FichaExtra),
            Activo = item.Activo
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "ADMINISTRADOR,RECEPCION")]
    public async Task<IActionResult> Edit(int id, PacienteFormModel model)
    {
        var profile = await LoadProfileContextAsync();
        if (!profile.PuedeGestionarPacientes)
        {
            return AccessDeniedView(profile, "Edición de Pacientes", "ADMINISTRADOR, VETERINARIO o RECEPCION");
        }

        model.Id = id;
        if (!ModelState.IsValid)
        {
            await LoadPropietariosDropdownAsync(model.PropietarioId);
            return View(model);
        }

        var result = await repository.UpdateAsync(id, model);
        if (!result.Success)
        {
            ApplyOperationError(result);
            await LoadPropietariosDropdownAsync(model.PropietarioId);
            return View(model);
        }

        TempData["SuccessMessage"] = $"Paciente '{result.Data!.Nombre}' actualizado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "ADMINISTRADOR,RECEPCION")]
    public async Task<IActionResult> ToggleActivo(int id, bool activo, string? search = null, string estado = "activos")
    {
        var profile = await LoadProfileContextAsync();
        if (!profile.PuedeGestionarPacientes)
        {
            return AccessDeniedView(profile, "Estado de Pacientes", "ADMINISTRADOR, VETERINARIO o RECEPCION");
        }

        var result = await repository.SetActivoAsync(id, activo);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
        }
        else
        {
            TempData["SuccessMessage"] = activo
                ? $"Paciente '{result.Data!.Nombre}' reactivado."
                : $"Paciente '{result.Data!.Nombre}' desactivado.";
        }

        return RedirectToAction(nameof(Index), new { search, estado });
    }

    private async Task LoadPropietariosDropdownAsync(int? selectedId = null)
    {
        var propietarios = await propietarioRepository.ListAsync(activo: true);
        ViewBag.Propietarios = new SelectList(
            propietarios.Select(p => new { p.Id, Display = $"{p.Nombre} ({p.Identificacion})" }),
            "Id",
            "Display",
            selectedId);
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
