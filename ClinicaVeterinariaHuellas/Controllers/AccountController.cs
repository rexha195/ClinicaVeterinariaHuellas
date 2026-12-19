using System.Security.Claims;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using ClinicaVeterinariaHuellas.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaVeterinariaHuellas.Controllers;

[Authorize]
public sealed class AccountController(
    IConfiguration configuration,
    IWebHostEnvironment environment,
    IUsuarioRepository usuarios,
    IGoogleUserProvisioningService googleUsers,
    ILogger<AccountController> logger) : Controller
{
    [AllowAnonymous]
    public async Task<IActionResult> Login(string? returnUrl = null, string? error = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        ViewBag.Error = error;
        ViewBag.GoogleConfigured =
            !string.IsNullOrWhiteSpace(configuration["Authentication:Google:ClientId"]) &&
            !string.IsNullOrWhiteSpace(configuration["Authentication:Google:ClientSecret"]);
        ViewBag.IsDevelopment = environment.IsDevelopment();
        ViewBag.DemoProfiles = environment.IsDevelopment()
            ? await usuarios.ListAsync(activo: true)
            : [];
        return View();
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult ExternalLogin(string? returnUrl = null)
    {
        if (string.IsNullOrWhiteSpace(configuration["Authentication:Google:ClientId"]) ||
            string.IsNullOrWhiteSpace(configuration["Authentication:Google:ClientSecret"]))
        {
            return RedirectToAction(nameof(Login), new
            {
                returnUrl,
                error = "Google OAuth no está configurado. Añada Authentication:Google:ClientId y ClientSecret mediante dotnet user-secrets."
            });
        }

        var callback = Url.Action(nameof(ExternalLoginCallback), values: new { returnUrl })!;
        return Challenge(new AuthenticationProperties { RedirectUri = callback }, "Google");
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> ExternalLoginCallback(string? returnUrl = null)
    {
        var external = await HttpContext.AuthenticateAsync("External");
        if (!external.Succeeded || external.Principal is null)
        {
            if (external.Failure is not null)
            {
                logger.LogError("Google callback authentication failed: {FailureMessage}", external.Failure.Message);
            }
            else
            {
                logger.LogError(
                    "Google callback authentication did not succeed. Succeeded: {Succeeded}; principal present: {PrincipalPresent}.",
                    external.Succeeded,
                    external.Principal is not null);
            }

            return RedirectToAction(nameof(Login), new { returnUrl, error = "No se pudo completar el inicio de sesión con Google." });
        }

        var subject = external.Principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var email = external.Principal.FindFirstValue(ClaimTypes.Email);
        var name = external.Principal.FindFirstValue(ClaimTypes.Name);
        if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(name))
        {
            var missingClaims = new List<string>();
            if (string.IsNullOrWhiteSpace(subject)) missingClaims.Add(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(email)) missingClaims.Add(ClaimTypes.Email);
            if (string.IsNullOrWhiteSpace(name)) missingClaims.Add(ClaimTypes.Name);
            logger.LogError("Google callback rejected the profile because required claims are missing: {MissingClaims}", string.Join(", ", missingClaims));
            await HttpContext.SignOutAsync("External");
            return RedirectToAction(nameof(Login), new { returnUrl, error = "La cuenta de Google no proporcionó un perfil verificado válido." });
        }

        try
        {
            var user = await googleUsers.FindOrCreateAsync(subject, email, name, HttpContext.RequestAborted);
            await HttpContext.SignOutAsync("External");
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                AccountClaimsFactory.Create(user),
                new AuthenticationProperties { IsPersistent = false, AllowRefresh = true });
        }
        catch (InvalidOperationException ex)
        {
            logger.LogError("Google callback provisioning failed with {ExceptionType}: {ErrorMessage}", ex.GetType().Name, ex.Message);
            await HttpContext.SignOutAsync("External");
            return RedirectToAction(nameof(Login), new { returnUrl, error = ex.Message });
        }

        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction("Index", "Home");
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DemoLogin(int usuarioId, string? returnUrl = null)
    {
        if (!environment.IsDevelopment())
        {
            return NotFound();
        }

        var user = await usuarios.GetByIdAsync(usuarioId);
        if (user is null || !user.Activo)
        {
            return RedirectToAction(nameof(Login), new { returnUrl, error = "El perfil local seleccionado no existe o está inactivo." });
        }

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            AccountClaimsFactory.Create(user),
            new AuthenticationProperties { IsPersistent = false, AllowRefresh = true });
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();
}
