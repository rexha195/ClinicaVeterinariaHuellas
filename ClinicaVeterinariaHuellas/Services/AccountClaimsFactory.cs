using System.Security.Claims;
using ClinicaVeterinariaHuellas.Models;

namespace ClinicaVeterinariaHuellas.Services;

public static class AccountClaimsFactory
{
    public static ClaimsPrincipal Create(UsuarioDto usuario)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim(ClaimTypes.Name, usuario.Nombre),
            new Claim(ClaimTypes.Email, usuario.Correo),
            new Claim(ClaimTypes.Role, usuario.Rol),
            new Claim("codigo", usuario.Codigo)
        };
        var identity = new ClaimsIdentity(claims, "Cookies", ClaimTypes.Name, ClaimTypes.Role);
        return new ClaimsPrincipal(identity);
    }
}
