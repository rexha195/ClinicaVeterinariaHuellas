using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using ClinicaVeterinariaHuellas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaVeterinariaHuellas.Controllers;

[Authorize(Roles = "ADMINISTRADOR,VETERINARIO,RECEPCION,READONLY")]
public class PropietariosController(
    ICurrentProfileService profileService,
    IPropietarioRepository repository) : BaseMvcController(profileService)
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
        ViewBag.CanEdit = profile.PuedeGestionarPropietarios;
        var items = await repository.ListAsync(search, filtroActivo);
        return View(items);
    }

    [Authorize(Roles = "ADMINISTRADOR,RECEPCION")]
    public async Task<IActionResult> Create()
    {
        var profile = await LoadProfileContextAsync();
        if (!profile.PuedeGestionarPropietarios)
        {
            return AccessDeniedView(profile, "Registro de Propietarios", "ADMINISTRADOR o RECEPCION");
        }
        return View(new PropietarioFormModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "ADMINISTRADOR,RECEPCION")]
    public async Task<IActionResult> Create(PropietarioFormModel model)
    {
        var profile = await LoadProfileContextAsync();
        if (!profile.PuedeGestionarPropietarios)
        {
            return AccessDeniedView(profile, "Registro de Propietarios", "ADMINISTRADOR o RECEPCION");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await repository.CreateAsync(model);
        if (!result.Success)
        {
            ApplyOperationError(result);
            return View(model);
        }

        TempData["SuccessMessage"] = $"Propietario '{result.Data!.Nombre}' registrado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "ADMINISTRADOR,RECEPCION")]
    public async Task<IActionResult> Edit(int id)
    {
        var profile = await LoadProfileContextAsync();
        if (!profile.PuedeGestionarPropietarios)
        {
            return AccessDeniedView(profile, "Edición de Propietarios", "ADMINISTRADOR o RECEPCION");
        }

        var item = await repository.GetByIdAsync(id);
        if (item is null)
        {
            TempData["ErrorMessage"] = $"No se encontró el propietario #{id}.";
            return RedirectToAction(nameof(Index));
        }

        return View(new PropietarioFormModel
        {
            Id = item.Id,
            Identificacion = item.Identificacion,
            Nombre = item.Nombre,
            Telefono = item.Telefono,
            Correo = item.Correo,
            Direccion = item.Direccion,
            Activo = item.Activo
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "ADMINISTRADOR,RECEPCION")]
    public async Task<IActionResult> Edit(int id, PropietarioFormModel model)
    {
        var profile = await LoadProfileContextAsync();
        if (!profile.PuedeGestionarPropietarios)
        {
            return AccessDeniedView(profile, "Edición de Propietarios", "ADMINISTRADOR o RECEPCION");
        }

        model.Id = id;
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

        TempData["SuccessMessage"] = $"Propietario '{result.Data!.Nombre}' actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "ADMINISTRADOR,RECEPCION")]
    public async Task<IActionResult> ToggleActivo(int id, bool activo, string? search = null, string estado = "activos")
    {
        var profile = await LoadProfileContextAsync();
        if (!profile.PuedeGestionarPropietarios)
        {
            return AccessDeniedView(profile, "Estado de Propietarios", "ADMINISTRADOR o RECEPCION");
        }

        var result = await repository.SetActivoAsync(id, activo);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
        }
        else
        {
            TempData["SuccessMessage"] = activo
                ? $"Propietario '{result.Data!.Nombre}' reactivado."
                : $"Propietario '{result.Data!.Nombre}' desactivado.";
        }

        return RedirectToAction(nameof(Index), new { search, estado });
    }
}
