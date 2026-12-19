using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using System.Security.Claims;

namespace ClinicaVeterinariaHuellas.Services;

public record ActiveProfile(int UsuarioId, string Codigo, string Nombre, string Rol)
{
    public bool EsAdministrador => Rol == "ADMINISTRADOR";
    public bool EsVeterinario => Rol == "VETERINARIO";
    public bool EsRecepcion => Rol == "RECEPCION";
    public bool EsReadOnly => Rol == "READONLY";

    public bool PuedeGestionarUsuarios => EsAdministrador;
    public bool PuedeVerAuditoria => EsAdministrador;
    public bool PuedeGestionarPropietarios => EsAdministrador || EsRecepcion;
    public bool PuedeGestionarPacientes => EsAdministrador || EsRecepcion;
    public bool PuedeGestionarCitas => EsAdministrador || EsRecepcion;
    public bool PuedeGestionarExpedientes => EsAdministrador || EsVeterinario;
}

public interface ICurrentProfileService
{
    Task<ActiveProfile> GetActiveProfileAsync();
    Task<List<UsuarioDto>> GetSelectableUsersAsync();
    bool IsDevelopment { get; }
}

public class CurrentProfileService(
    IHttpContextAccessor httpContextAccessor,
    IUsuarioRepository usuarioRepository,
    IWebHostEnvironment environment) : ICurrentProfileService
{
    public bool IsDevelopment => environment.IsDevelopment();

    public async Task<List<UsuarioDto>> GetSelectableUsersAsync()
    {
        if (!IsDevelopment)
        {
            return [];
        }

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

    public Task<ActiveProfile> GetActiveProfileAsync()
    {
        var principal = httpContextAccessor.HttpContext?.User;
        var id = int.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ? userId : 0;
        var codigo = principal?.FindFirstValue("codigo") ?? string.Empty;
        var nombre = principal?.FindFirstValue(ClaimTypes.Name) ?? string.Empty;
        var rol = principal?.FindFirstValue(ClaimTypes.Role) ?? "READONLY";
        return Task.FromResult(new ActiveProfile(id, codigo, nombre, rol));
    }
}
