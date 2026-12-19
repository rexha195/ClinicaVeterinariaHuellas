using System.Security.Cryptography;
using System.Text;
using ClinicaVeterinariaHuellas.Data;
using ClinicaVeterinariaHuellas.Models;
using Microsoft.EntityFrameworkCore;

namespace ClinicaVeterinariaHuellas.Services;

public interface IGoogleUserProvisioningService
{
    Task<UsuarioDto> FindOrCreateAsync(string googleSubject, string email, string name, CancellationToken cancellationToken = default);
}

public sealed class GoogleUserProvisioningService(HuellasDbContext db) : IGoogleUserProvisioningService
{
    public async Task<UsuarioDto> FindOrCreateAsync(
        string googleSubject,
        string email,
        string name,
        CancellationToken cancellationToken = default)
    {
        var subject = googleSubject.Trim();
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var normalizedName = name.Trim();
        if (subject.Length is 0 or > 255 || normalizedEmail.Length is 0 or > 150 || normalizedName.Length is 0)
        {
            throw new InvalidOperationException("Google devolvió un identificador o perfil incompleto.");
        }

        var user = await db.Usuarios.SingleOrDefaultAsync(u => u.GoogleSubject == subject, cancellationToken);
        if (user is null)
        {
            user = await db.Usuarios.SingleOrDefaultAsync(
                u => u.Correo.ToLower() == normalizedEmail,
                cancellationToken);

            if (user is not null)
            {
                if (user.GoogleSubject is not null && user.GoogleSubject != subject)
                {
                    throw new InvalidOperationException("El correo ya está vinculado a otra cuenta de Google.");
                }

                user.GoogleSubject = subject;
            }
            else
            {
                var googleKey = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(subject)))[..16];
                user = new Usuario
                {
                    Codigo = $"GGL-{googleKey}",
                    Identificacion = $"GOOGLE-{googleKey}",
                    Nombre = normalizedName[..Math.Min(normalizedName.Length, 120)],
                    Correo = normalizedEmail,
                    Rol = "READONLY",
                    Activo = true,
                    GoogleSubject = subject
                };
                db.Usuarios.Add(user);
            }

            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                db.ChangeTracker.Clear();
                user = await db.Usuarios.SingleOrDefaultAsync(u => u.GoogleSubject == subject, cancellationToken);
                if (user is null)
                {
                    throw;
                }
            }
        }

        if (!user.Activo)
        {
            throw new InvalidOperationException("La cuenta está desactivada. Contacte al administrador de la clínica.");
        }

        return new UsuarioDto
        {
            Id = user.Id,
            Codigo = user.Codigo,
            Nombre = user.Nombre,
            Correo = user.Correo,
            Rol = user.Rol,
            Activo = user.Activo
        };
    }
}
