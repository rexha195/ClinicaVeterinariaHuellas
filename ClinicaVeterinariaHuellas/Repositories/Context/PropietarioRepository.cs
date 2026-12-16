using ClinicaVeterinariaHuellas.Data;
using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Common;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ClinicaVeterinariaHuellas.Repositories.Context;

public class PropietarioRepository(HuellasDbContext db) : IPropietarioRepository
{
    private static readonly IReadOnlyDictionary<string, (string Field, string Message)> UniqueMap =
        new Dictionary<string, (string Field, string Message)>(StringComparer.OrdinalIgnoreCase)
        {
            ["uq_propietarios_identificacion"] = ("Identificacion", "Ya existe un propietario con esta identificación")
        };

    public async Task<List<PropietarioDto>> ListAsync(string? search = null, bool? activo = true)
    {
        var query = db.Propietarios.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p =>
                p.Nombre.ToLower().Contains(term) ||
                p.Identificacion.ToLower().Contains(term));
        }

        if (activo.HasValue)
        {
            query = query.Where(p => p.Activo == activo.Value);
        }

        return await query
            .OrderBy(p => p.Nombre)
            .Select(p => ToDto(p))
            .ToListAsync();
    }

    public async Task<PropietarioDto?> GetByIdAsync(int id)
    {
        return await db.Propietarios
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => ToDto(p))
            .FirstOrDefaultAsync();
    }

    public async Task<OperationResult<PropietarioDto>> CreateAsync(PropietarioFormModel model)
    {
        var entity = new Propietario
        {
            Identificacion = model.Identificacion.Trim(),
            Nombre = model.Nombre.Trim(),
            Telefono = model.Telefono.Trim(),
            Correo = string.IsNullOrWhiteSpace(model.Correo) ? null : model.Correo.Trim().ToLowerInvariant(),
            Direccion = model.Direccion.Trim(),
            Activo = model.Activo
        };

        try
        {
            db.Propietarios.Add(entity);
            await db.SaveChangesAsync();
            return OperationResult<PropietarioDto>.Ok(ToDto(entity));
        }
        catch (Exception ex)
        {
            return PostgresErrorMapper.MapException<PropietarioDto>(ex, UniqueMap);
        }
    }

    public async Task<OperationResult<PropietarioDto>> UpdateAsync(int id, PropietarioFormModel model)
    {
        var entity = await db.Propietarios.FirstOrDefaultAsync(p => p.Id == id);
        if (entity is null)
        {
            return OperationResult<PropietarioDto>.Fail(OperationErrorType.NotFound, $"No se encontró el propietario #{id}.");
        }

        entity.Identificacion = model.Identificacion.Trim();
        entity.Nombre = model.Nombre.Trim();
        entity.Telefono = model.Telefono.Trim();
        entity.Correo = string.IsNullOrWhiteSpace(model.Correo) ? null : model.Correo.Trim().ToLowerInvariant();
        entity.Direccion = model.Direccion.Trim();
        entity.Activo = model.Activo;

        try
        {
            await db.SaveChangesAsync();
            return OperationResult<PropietarioDto>.Ok(ToDto(entity));
        }
        catch (Exception ex)
        {
            return PostgresErrorMapper.MapException<PropietarioDto>(ex, UniqueMap);
        }
    }

    public async Task<OperationResult<PropietarioDto>> SetActivoAsync(int id, bool activo)
    {
        var entity = await db.Propietarios.FirstOrDefaultAsync(p => p.Id == id);
        if (entity is null)
        {
            return OperationResult<PropietarioDto>.Fail(OperationErrorType.NotFound, $"No se encontró el propietario #{id}.");
        }

        entity.Activo = activo;
        try
        {
            await db.SaveChangesAsync();
            return OperationResult<PropietarioDto>.Ok(ToDto(entity));
        }
        catch (Exception ex)
        {
            return PostgresErrorMapper.MapException<PropietarioDto>(ex, UniqueMap);
        }
    }

    private static PropietarioDto ToDto(Propietario p) => new()
    {
        Id = p.Id,
        Identificacion = p.Identificacion,
        Nombre = p.Nombre,
        Telefono = p.Telefono,
        Correo = p.Correo,
        Direccion = p.Direccion,
        Activo = p.Activo
    };
}
