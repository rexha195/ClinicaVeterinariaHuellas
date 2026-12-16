using ClinicaVeterinariaHuellas.Data;
using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Common;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ClinicaVeterinariaHuellas.Repositories.Context;

public class UsuarioRepository(HuellasDbContext db) : IUsuarioRepository
{
    private static readonly IReadOnlyDictionary<string, (string Field, string Message)> UniqueMap =
        new Dictionary<string, (string Field, string Message)>(StringComparer.OrdinalIgnoreCase)
        {
            ["uq_usuarios_codigo"] = ("Codigo", "Ya existe un usuario con este código."),
            ["uq_usuarios_identificacion"] = ("Identificacion", "Ya existe un usuario con esta identificación."),
            ["uq_usuarios_correo"] = ("Correo", "Ya existe un usuario con este correo electrónico.")
        };

    public async Task<List<UsuarioDto>> ListAsync(string? search = null, string? rol = null, bool? activo = null)
    {
        var query = db.Usuarios.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(u =>
                u.Nombre.ToLower().Contains(term) ||
                u.Codigo.ToLower().Contains(term) ||
                u.Identificacion.ToLower().Contains(term) ||
                u.Correo.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(rol))
        {
            var r = rol.Trim().ToUpperInvariant();
            query = query.Where(u => u.Rol == r);
        }

        if (activo.HasValue)
        {
            query = query.Where(u => u.Activo == activo.Value);
        }

        return await query
            .OrderBy(u => u.Codigo)
            .Select(u => ToDto(u))
            .ToListAsync();
    }

    public async Task<UsuarioDto?> GetByIdAsync(int id)
    {
        return await db.Usuarios
            .AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => ToDto(u))
            .FirstOrDefaultAsync();
    }

    public async Task<OperationResult<UsuarioDto>> CreateAsync(UsuarioFormModel model)
    {
        var entity = new Usuario
        {
            Codigo = model.Codigo.Trim().ToUpperInvariant(),
            Identificacion = model.Identificacion.Trim(),
            Nombre = model.Nombre.Trim(),
            Correo = model.Correo.Trim().ToLowerInvariant(),
            Rol = model.Rol.Trim().ToUpperInvariant(),
            Activo = model.Activo
        };

        try
        {
            db.Usuarios.Add(entity);
            await db.SaveChangesAsync();
            return OperationResult<UsuarioDto>.Ok(ToDto(entity));
        }
        catch (Exception ex)
        {
            return PostgresErrorMapper.MapException<UsuarioDto>(ex, UniqueMap);
        }
    }

    public async Task<OperationResult<UsuarioDto>> UpdateAsync(int id, UsuarioFormModel model)
    {
        var entity = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id);
        if (entity is null)
        {
            return OperationResult<UsuarioDto>.Fail(OperationErrorType.NotFound, $"No se encontró el usuario #{id}.");
        }

        entity.Codigo = model.Codigo.Trim().ToUpperInvariant();
        entity.Identificacion = model.Identificacion.Trim();
        entity.Nombre = model.Nombre.Trim();
        entity.Correo = model.Correo.Trim().ToLowerInvariant();
        entity.Rol = model.Rol.Trim().ToUpperInvariant();
        entity.Activo = model.Activo;

        try
        {
            await db.SaveChangesAsync();
            return OperationResult<UsuarioDto>.Ok(ToDto(entity));
        }
        catch (Exception ex)
        {
            return PostgresErrorMapper.MapException<UsuarioDto>(ex, UniqueMap);
        }
    }

    public async Task<OperationResult<UsuarioDto>> SetActivoAsync(int id, bool activo)
    {
        var entity = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id);
        if (entity is null)
        {
            return OperationResult<UsuarioDto>.Fail(OperationErrorType.NotFound, $"No se encontró el usuario #{id}.");
        }

        entity.Activo = activo;
        try
        {
            await db.SaveChangesAsync();
            return OperationResult<UsuarioDto>.Ok(ToDto(entity));
        }
        catch (Exception ex)
        {
            return PostgresErrorMapper.MapException<UsuarioDto>(ex, UniqueMap);
        }
    }

    private static UsuarioDto ToDto(Usuario u) => new()
    {
        Id = u.Id,
        Codigo = u.Codigo,
        Identificacion = u.Identificacion,
        Nombre = u.Nombre,
        Correo = u.Correo,
        Rol = u.Rol,
        Activo = u.Activo
    };
}
