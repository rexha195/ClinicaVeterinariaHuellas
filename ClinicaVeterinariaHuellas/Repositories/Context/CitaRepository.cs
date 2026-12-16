using ClinicaVeterinariaHuellas.Data;
using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Common;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ClinicaVeterinariaHuellas.Repositories.Context;

public class CitaRepository(HuellasDbContext db) : ICitaRepository
{
    private static readonly IReadOnlyDictionary<string, (string Field, string Message)> UniqueMap =
        new Dictionary<string, (string Field, string Message)>(StringComparer.OrdinalIgnoreCase)
        {
            ["uq_citas_codigo"] = ("Codigo", "Ya existe una cita registrada con este código.")
        };

    public async Task<List<AgendaCitaVista>> ListAgendaAsync(int? pacienteId = null, int? veterinarioId = null, string? estado = null)
    {
        var query = db.AgendaCitasVista.AsNoTracking().AsQueryable();

        if (pacienteId.HasValue)
        {
            query = query.Where(c => c.PacienteId == pacienteId.Value);
        }

        if (veterinarioId.HasValue)
        {
            query = query.Where(c => c.VeterinarioId == veterinarioId.Value);
        }

        if (!string.IsNullOrWhiteSpace(estado))
        {
            var est = estado.Trim().ToUpperInvariant();
            query = query.Where(c => c.Estado == est);
        }

        return await query
            .OrderByDescending(c => c.FechaHora)
            .ThenByDescending(c => c.CitaId)
            .ToListAsync();
    }

    public async Task<AgendaCitaVista?> GetAgendaByIdAsync(int id)
    {
        return await db.AgendaCitasVista
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CitaId == id);
    }

    public async Task<List<AgendaCitaVista>> ListCitasSinExpedienteAsync()
    {
        var citasConExpediente = db.ExpedientesClinicos.Select(e => e.CitaId);
        return await db.AgendaCitasVista
            .AsNoTracking()
            .Where(c => c.Estado != "CANCELADA" && !citasConExpediente.Contains(c.CitaId))
            .OrderByDescending(c => c.FechaHora)
            .ToListAsync();
    }

    public async Task<OperationResult<AgendaCitaVista>> CreateAsync(CitaCreateModel model)
    {
        var entity = new Cita
        {
            Codigo = model.Codigo.Trim().ToUpperInvariant(),
            PacienteId = model.PacienteId,
            VeterinarioId = model.VeterinarioId,
            FechaHora = CostaRicaTimeHelper.ToUtcDateTimeOffset(model.FechaHora),
            Motivo = model.Motivo.Trim(),
            Estado = "PROGRAMADA",
            CreadaEn = DateTimeOffset.UtcNow
        };

        try
        {
            db.Citas.Add(entity);
            await db.SaveChangesAsync();
            var vista = await GetAgendaByIdAsync(entity.Id);
            return OperationResult<AgendaCitaVista>.Ok(vista!);
        }
        catch (Exception ex)
        {
            return PostgresErrorMapper.MapException<AgendaCitaVista>(ex, UniqueMap);
        }
    }

    public async Task<OperationResult<AgendaCitaVista>> UpdateAsync(int id, CitaUpdateModel model)
    {
        var entity = await db.Citas.FirstOrDefaultAsync(c => c.Id == id);
        if (entity is null)
        {
            return OperationResult<AgendaCitaVista>.Fail(OperationErrorType.NotFound, $"No se encontró la cita #{id}.");
        }

        entity.PacienteId = model.PacienteId;
        entity.VeterinarioId = model.VeterinarioId;
        entity.FechaHora = CostaRicaTimeHelper.ToUtcDateTimeOffset(model.FechaHora);
        entity.Motivo = model.Motivo.Trim();
        entity.Estado = model.Estado.Trim().ToUpperInvariant();

        try
        {
            await db.SaveChangesAsync();
            var vista = await GetAgendaByIdAsync(entity.Id);
            return OperationResult<AgendaCitaVista>.Ok(vista!);
        }
        catch (Exception ex)
        {
            return PostgresErrorMapper.MapException<AgendaCitaVista>(ex, UniqueMap);
        }
    }

    public async Task<OperationResult<AgendaCitaVista>> CambiarEstadoAsync(int id, string nuevoEstado)
    {
        var entity = await db.Citas.FirstOrDefaultAsync(c => c.Id == id);
        if (entity is null)
        {
            return OperationResult<AgendaCitaVista>.Fail(OperationErrorType.NotFound, $"No se encontró la cita #{id}.");
        }

        var estadoNormalizado = nuevoEstado.Trim().ToUpperInvariant();
        if (entity.Estado == estadoNormalizado)
        {
            var actual = await GetAgendaByIdAsync(entity.Id);
            return OperationResult<AgendaCitaVista>.Ok(actual!);
        }

        entity.Estado = estadoNormalizado;
        try
        {
            await db.SaveChangesAsync();
            var vista = await GetAgendaByIdAsync(entity.Id);
            return OperationResult<AgendaCitaVista>.Ok(vista!);
        }
        catch (Exception ex)
        {
            return PostgresErrorMapper.MapException<AgendaCitaVista>(ex, UniqueMap);
        }
    }
}
