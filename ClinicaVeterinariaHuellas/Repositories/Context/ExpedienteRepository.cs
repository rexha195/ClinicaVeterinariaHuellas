using ClinicaVeterinariaHuellas.Data;
using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Common;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ClinicaVeterinariaHuellas.Repositories.Context;

public class ExpedienteRepository(HuellasDbContext db) : IExpedienteRepository
{
    private static readonly IReadOnlyDictionary<string, (string Field, string Message)> UniqueMap =
        new Dictionary<string, (string Field, string Message)>(StringComparer.OrdinalIgnoreCase)
        {
            ["uq_expedientes_cita"] = ("CitaId", "Ya existe un expediente clínico registrado para esta cita.")
        };

    public async Task<List<HistorialExpedienteVista>> ListHistorialAsync(int? pacienteId = null, int? veterinarioId = null, bool? cerrado = null)
    {
        var query = db.HistorialExpedientesVista.AsNoTracking().AsQueryable();

        if (pacienteId.HasValue)
        {
            query = query.Where(e => e.PacienteId == pacienteId.Value);
        }

        if (veterinarioId.HasValue)
        {
            query = query.Where(e => e.VeterinarioId == veterinarioId.Value);
        }

        if (cerrado.HasValue)
        {
            query = query.Where(e => e.Cerrado == cerrado.Value);
        }

        return await query.ToListAsync();
    }

    public async Task<HistorialExpedienteVista?> GetByIdAsync(int id)
    {
        return await db.HistorialExpedientesVista
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.ExpedienteId == id);
    }

    public async Task<OperationResult<HistorialExpedienteVista>> CreateAsync(ExpedienteFormModel model)
    {
        if (!PostgresErrorMapper.TryValidateJsonObject(model.SignosVitales, "signos_vitales", out var normalizedJson, out var jsonError))
        {
            return OperationResult<HistorialExpedienteVista>.Fail(OperationErrorType.Validation, jsonError, "SignosVitales");
        }

        var cita = await db.Citas.FirstOrDefaultAsync(c => c.Id == model.CitaId);
        if (cita is null)
        {
            return OperationResult<HistorialExpedienteVista>.Fail(OperationErrorType.Validation, $"La cita #{model.CitaId} no existe.", "CitaId");
        }

        var pacienteId = model.PacienteId > 0 ? model.PacienteId : cita.PacienteId;
        var veterinarioId = model.VeterinarioId > 0 ? model.VeterinarioId : cita.VeterinarioId;

        var entity = new ExpedienteClinico
        {
            CitaId = model.CitaId,
            PacienteId = pacienteId,
            VeterinarioId = veterinarioId,
            Diagnostico = model.Diagnostico.Trim(),
            Tratamiento = model.Tratamiento.Trim(),
            SignosVitales = normalizedJson,
            Cerrado = model.Cerrado,
            RegistradoEn = DateTimeOffset.UtcNow
        };

        try
        {
            db.ExpedientesClinicos.Add(entity);
            await db.SaveChangesAsync();
            var vista = await GetByIdAsync(entity.Id);
            return OperationResult<HistorialExpedienteVista>.Ok(vista!);
        }
        catch (Exception ex)
        {
            return PostgresErrorMapper.MapException<HistorialExpedienteVista>(ex, UniqueMap);
        }
    }

    public async Task<OperationResult<HistorialExpedienteVista>> UpdateAsync(int id, ExpedienteFormModel model)
    {
        if (!PostgresErrorMapper.TryValidateJsonObject(model.SignosVitales, "signos_vitales", out var normalizedJson, out var jsonError))
        {
            return OperationResult<HistorialExpedienteVista>.Fail(OperationErrorType.Validation, jsonError, "SignosVitales");
        }

        var entity = await db.ExpedientesClinicos.FirstOrDefaultAsync(e => e.Id == id);
        if (entity is null)
        {
            return OperationResult<HistorialExpedienteVista>.Fail(OperationErrorType.NotFound, $"No se encontró el expediente clínico #{id}.");
        }

        entity.Diagnostico = model.Diagnostico.Trim();
        entity.Tratamiento = model.Tratamiento.Trim();
        entity.SignosVitales = normalizedJson;
        entity.Cerrado = model.Cerrado;

        try
        {
            await db.SaveChangesAsync();
            var vista = await GetByIdAsync(entity.Id);
            return OperationResult<HistorialExpedienteVista>.Ok(vista!);
        }
        catch (Exception ex)
        {
            return PostgresErrorMapper.MapException<HistorialExpedienteVista>(ex, UniqueMap);
        }
    }

    public async Task<OperationResult<bool>> DeleteAsync(int id)
    {
        var entity = await db.ExpedientesClinicos.FirstOrDefaultAsync(e => e.Id == id);
        if (entity is null)
        {
            return OperationResult<bool>.Fail(OperationErrorType.NotFound, $"No se encontró el expediente clínico #{id}.");
        }

        try
        {
            db.ExpedientesClinicos.Remove(entity);
            await db.SaveChangesAsync();
            return OperationResult<bool>.Ok(true);
        }
        catch (Exception ex)
        {
            return PostgresErrorMapper.MapException<bool>(ex, UniqueMap);
        }
    }
}
