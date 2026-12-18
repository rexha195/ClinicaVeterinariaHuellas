using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using ClinicaVeterinariaHuellas.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaVeterinariaHuellas.Controllers;

[Authorize(Roles = "ADMINISTRADOR")]
public class UsuariosController(
    ICurrentProfileService profileService,
    IUsuarioRepository repository) : BaseMvcController(profileService)
{
    public async Task<IActionResult> Index(string? search = null, string? rol = null, string estado = "todos")
    {
        var profile = await LoadProfileContextAsync();
        if (!profile.PuedeGestionarUsuarios)
        {
            return AccessDeniedView(profile, "Usuarios / Personal", "ADMINISTRADOR");
        }

        bool? filtroActivo = estado switch
        {
            "activos" => true,
            "inactivos" => false,
            _ => null
        };

        ViewBag.Search = search;
        ViewBag.Rol = rol;
        ViewBag.Estado = estado;
        var items = await repository.ListAsync(search, rol, filtroActivo);
        return View(items);
    }

    public async Task<IActionResult> Create()
    {
        var profile = await LoadProfileContextAsync();
        if (!profile.PuedeGestionarUsuarios)
        {
            return AccessDeniedView(profile, "Registro de Usuarios", "ADMINISTRADOR");
        }
        return View(new UsuarioFormModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UsuarioFormModel model)
    {
        var profile = await LoadProfileContextAsync();
        if (!profile.PuedeGestionarUsuarios)
        {
            return AccessDeniedView(profile, "Registro de Usuarios", "ADMINISTRADOR");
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

        TempData["SuccessMessage"] = $"Usuario '{result.Data!.Nombre}' ({result.Data.Rol}) creado.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var profile = await LoadProfileContextAsync();
        if (!profile.PuedeGestionarUsuarios)
        {
            return AccessDeniedView(profile, "Edición de Usuarios", "ADMINISTRADOR");
        }

        var item = await repository.GetByIdAsync(id);
        if (item is null)
        {
            TempData["ErrorMessage"] = $"No se encontró el usuario #{id}.";
            return RedirectToAction(nameof(Index));
        }

        return View(new UsuarioFormModel
        {
            Id = item.Id,
            Codigo = item.Codigo,
            Identificacion = item.Identificacion,
            Nombre = item.Nombre,
            Correo = item.Correo,
            Rol = item.Rol,
            Activo = item.Activo
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UsuarioFormModel model)
    {
        var profile = await LoadProfileContextAsync();
        if (!profile.PuedeGestionarUsuarios)
        {
            return AccessDeniedView(profile, "Edición de Usuarios", "ADMINISTRADOR");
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

        TempData["SuccessMessage"] = $"Usuario '{result.Data!.Nombre}' actualizado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActivo(int id, bool activo, string? search = null, string? rol = null, string estado = "todos")
    {
        var profile = await LoadProfileContextAsync();
        if (!profile.PuedeGestionarUsuarios)
        {
            return AccessDeniedView(profile, "Estado de Usuarios", "ADMINISTRADOR");
        }

        var result = await repository.SetActivoAsync(id, activo);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
        }
        else
        {
            TempData["SuccessMessage"] = activo
                ? $"Usuario '{result.Data!.Nombre}' reactivado."
                : $"Usuario '{result.Data!.Nombre}' desactivado.";
        }

        return RedirectToAction(nameof(Index), new { search, rol, estado });
    }
}
