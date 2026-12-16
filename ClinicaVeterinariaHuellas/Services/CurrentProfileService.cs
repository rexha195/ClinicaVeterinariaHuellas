using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;

namespace ClinicaVeterinariaHuellas.Services;

public record ActiveProfile(int UsuarioId, string Codigo, string Nombre, string Rol)
{
    public bool EsAdministrador => Rol == "ADMINISTRADOR";
    public bool EsVeterinario => Rol == "VETERINARIO";
    public bool EsRecepcion => Rol == "RECEPCION";

    public bool PuedeGestionarUsuarios => EsAdministrador;
    public bool PuedeVerAuditoria => EsAdministrador;
    public bool PuedeGestionarPropietarios => EsAdministrador || EsRecepcion;
    public bool PuedeGestionarPacientes => EsAdministrador || EsRecepcion || EsVeterinario;
    public bool PuedeGestionarCitas => EsAdministrador || EsRecepcion || EsVeterinario;
    public bool PuedeGestionarExpedientes => EsAdministrador || EsVeterinario;
}

public interface ICurrentProfileService
{
    Task<ActiveProfile> GetActiveProfileAsync();
    Task<List<UsuarioDto>> GetSelectableUsersAsync();
    void SetProfileCookie(int usuarioId);
}

public class CurrentProfileService(
    IHttpContextAccessor httpContextAccessor,
    IUsuarioRepository usuarioRepository) : ICurrentProfileService
{
    public const string CookieName = "Huellas.PerfilUsuarioId";

    public async Task<List<UsuarioDto>> GetSelectableUsersAsync()
    {
        var activos = await usuarioRepository.ListAsync(activo: true);
        return activos
            .OrderBy(u => u.Rol switch
            {
                "ADMINISTRADOR" => 1,
                "VETERINARIO" => 2,
                "RECEPCION" => 3,
                _ => 4
            })
            .ThenBy(u => u.Nombre)
            .ToList();
    }

    public async Task<ActiveProfile> GetActiveProfileAsync()
    {
        var users = await GetSelectableUsersAsync();
        var fallback = users.FirstOrDefault(u => u.Rol == "ADMINISTRADOR")
                       ?? users.FirstOrDefault()
                       ?? new UsuarioDto { Id = 1, Codigo = "USR-001", Nombre = "Administrador Local", Rol = "ADMINISTRADOR" };

        var cookieValue = httpContextAccessor.HttpContext?.Request.Cookies[CookieName];
        if (int.TryParse(cookieValue, out var selectedId))
        {
            var matched = users.FirstOrDefault(u => u.Id == selectedId);
            if (matched is not null)
            {
                return new ActiveProfile(matched.Id, matched.Codigo, matched.Nombre, matched.Rol);
            }
        }

        return new ActiveProfile(fallback.Id, fallback.Codigo, fallback.Nombre, fallback.Rol);
    }

    public void SetProfileCookie(int usuarioId)
    {
        var context = httpContextAccessor.HttpContext;
        if (context is null)
        {
            return;
        }

        context.Response.Cookies.Append(
            CookieName,
            usuarioId.ToString(),
            new CookieOptions
            {
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Expires = DateTimeOffset.UtcNow.AddDays(7)
            });
    }
}
