using ClinicaVeterinariaHuellas.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaVeterinariaHuellas.Controllers;

public class PerfilController(ICurrentProfileService profileService) : Controller
{
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Cambiar(int usuarioId, string? returnUrl = null)
    {
        if (usuarioId > 0)
        {
            profileService.SetProfileCookie(usuarioId);
            TempData["SuccessMessage"] = "Perfil de sesión actualizado correctamente.";
        }

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }
}
