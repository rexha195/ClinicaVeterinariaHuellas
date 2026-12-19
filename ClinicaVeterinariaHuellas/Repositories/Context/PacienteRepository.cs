using ClinicaVeterinariaHuellas.Data;
using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Common;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ClinicaVeterinariaHuellas.Repositories.Context;

public class PacienteRepository(HuellasDbContext db) : IPacienteRepository
{
    private static readonly IReadOnlyDictionary<string, (string Field, string Message)> UniqueMap =
        new Dictionary<string, (string Field, string Message)>(StringComparer.OrdinalIgnoreCase)
        {
            ["uq_pacientes_codigo"] = ("Codigo", "Ya existe un paciente registrado con este código.")
        };

    public async Task<List<PacienteDto>> ListAsync(string? search = null, bool? activo = null, int? propietarioId = null)
    {
        var query = db.Pacientes
            .AsNoTracking()
            .Include(p => p.Propietario)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim().ToLower()}%";
            query = query.Where(p =>
                EF.Functions.ILike(p.Nombre.ToLower(), term) ||
                EF.Functions.ILike(p.Codigo.ToLower(), term) ||
                EF.Functions.ILike(p.Propietario!.Nombre.ToLower(), term) ||
                EF.Functions.ILike(p.Propietario.Identificacion.ToLower(), term));
        }

        if (activo.HasValue)
        {
            query = query.Where(p => p.Activo == activo.Value);
        }

        if (propietarioId.HasValue)
        {
            query = query.Where(p => p.PropietarioId == propietarioId.Value);
        }

        return await query
            .OrderBy(p => p.Codigo)
            .Select(p => ToDto(p))
            .ToListAsync();
    }

    public async Task<PacienteDto?> GetByIdAsync(int id)
    {
        return await db.Pacientes
            .AsNoTracking()
            .Include(p => p.Propietario)
            .Where(p => p.Id == id)
            .Select(p => ToDto(p))
            .FirstOrDefaultAsync();
    }

    public async Task<OperationResult<PacienteDto>> CreateAsync(PacienteFormModel model)
    {
        if (!PostgresErrorMapper.TryValidateJsonObject(model.FichaExtra, "ficha_extra", out var normalizedJson, out var jsonError))
        {
            return OperationResult<PacienteDto>.Fail(OperationErrorType.Validation, jsonError, "FichaExtra");
        }

        var entity = new Paciente
        {
            Codigo = model.Codigo.Trim().ToUpperInvariant(),
            PropietarioId = model.PropietarioId,
            Nombre = model.Nombre.Trim(),
            Especie = model.Especie.Trim(),
            Raza = model.Raza.Trim(),
            Sexo = model.Sexo.Trim().ToUpperInvariant(),
            PesoKg = model.PesoKg,
            FichaExtra = normalizedJson,
            Activo = model.Activo
        };

        try
        {
            db.Pacientes.Add(entity);
            await db.SaveChangesAsync();
            var created = await GetByIdAsync(entity.Id);
            return OperationResult<PacienteDto>.Ok(created!);
        }
        catch (Exception ex)
        {
            return PostgresErrorMapper.MapException<PacienteDto>(ex, UniqueMap);
        }
    }

    public async Task<OperationResult<PacienteDto>> UpdateAsync(int id, PacienteFormModel model)
    {
        if (!PostgresErrorMapper.TryValidateJsonObject(model.FichaExtra, "ficha_extra", out var normalizedJson, out var jsonError))
        {
            return OperationResult<PacienteDto>.Fail(OperationErrorType.Validation, jsonError, "FichaExtra");
        }

        var entity = await db.Pacientes.FirstOrDefaultAsync(p => p.Id == id);
        if (entity is null)
        {
            return OperationResult<PacienteDto>.Fail(OperationErrorType.NotFound, $"No se encontró el paciente #{id}.");
        }

        entity.Codigo = model.Codigo.Trim().ToUpperInvariant();
        entity.PropietarioId = model.PropietarioId;
        entity.Nombre = model.Nombre.Trim();
        entity.Especie = model.Especie.Trim();
        entity.Raza = model.Raza.Trim();
        entity.Sexo = model.Sexo.Trim().ToUpperInvariant();
        entity.PesoKg = model.PesoKg;
        entity.FichaExtra = normalizedJson;
        entity.Activo = model.Activo;

        try
        {
            await db.SaveChangesAsync();
            var updated = await GetByIdAsync(entity.Id);
            return OperationResult<PacienteDto>.Ok(updated!);
        }
        catch (Exception ex)
        {
            return PostgresErrorMapper.MapException<PacienteDto>(ex, UniqueMap);
        }
    }

    public async Task<OperationResult<PacienteDto>> SetActivoAsync(int id, bool activo)
    {
        var entity = await db.Pacientes.FirstOrDefaultAsync(p => p.Id == id);
        if (entity is null)
        {
            return OperationResult<PacienteDto>.Fail(OperationErrorType.NotFound, $"No se encontró el paciente #{id}.");
        }

        entity.Activo = activo;
        try
        {
            await db.SaveChangesAsync();
            var updated = await GetByIdAsync(entity.Id);
            return OperationResult<PacienteDto>.Ok(updated!);
        }
        catch (Exception ex)
        {
            return PostgresErrorMapper.MapException<PacienteDto>(ex, UniqueMap);
        }
    }

    private static PacienteDto ToDto(Paciente p) => new()
    {
        Id = p.Id,
        Codigo = p.Codigo,
        PropietarioId = p.PropietarioId,
        PropietarioNombre = p.Propietario?.Nombre ?? string.Empty,
        PropietarioIdentificacion = p.Propietario?.Identificacion ?? string.Empty,
        Nombre = p.Nombre,
        Especie = p.Especie,
        Raza = p.Raza,
        Sexo = p.Sexo,
        PesoKg = p.PesoKg,
        FichaExtra = p.FichaExtra,
        Activo = p.Activo
    };
}
