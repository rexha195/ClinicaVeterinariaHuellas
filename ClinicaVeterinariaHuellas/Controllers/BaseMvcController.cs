using ClinicaVeterinariaHuellas.Repositories.Common;
using ClinicaVeterinariaHuellas.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaVeterinariaHuellas.Controllers;

public abstract class BaseMvcController(ICurrentProfileService profileService) : Controller
{
    protected async Task<ActiveProfile> LoadProfileContextAsync()
    {
        var profile = await profileService.GetActiveProfileAsync();
        ViewBag.ActiveProfile = profile;
        ViewBag.SelectableUsers = await profileService.GetSelectableUsersAsync();
        ViewBag.IsDevelopment = profileService.IsDevelopment;
        return profile;
    }

    protected IActionResult AccessDeniedView(ActiveProfile profile, string modulo, string rolRequerido)
    {
        ViewData["Modulo"] = modulo;
        ViewData["RolRequerido"] = rolRequerido;
        ViewData["RolActual"] = profile.Rol;
        ViewData["UsuarioActual"] = profile.Nombre;
        return View("~/Views/Shared/AccesoRestringido.cshtml");
    }

    protected void ApplyOperationError<T>(OperationResult<T> result)
    {
        if (!string.IsNullOrWhiteSpace(result.FieldName))
        {
            ModelState.AddModelError(result.FieldName, result.ErrorMessage ?? "Error de validación.");
        }
        else
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "No se pudo completar la operación.");
        }
        ViewData["FriendlyError"] = result.ErrorMessage;
    }
}
