using ClinicaVeterinariaHuellas.Data;
using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ClinicaVeterinariaHuellas.Repositories.Context;

public class AuditoriaRepository(HuellasDbContext db) : IAuditoriaRepository
{
    public async Task<List<AuditoriaEvento>> ListAsync(string? tablaAfectada = null, string? operacion = null, int limit = 200)
    {
        var query = db.AuditoriaEventos.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(tablaAfectada))
        {
            var tabla = tablaAfectada.Trim().ToLowerInvariant();
            query = query.Where(a => a.TablaAfectada.ToLower() == tabla);
        }

        if (!string.IsNullOrWhiteSpace(operacion))
        {
            var op = operacion.Trim().ToUpperInvariant();
            query = query.Where(a => a.Operacion == op);
        }

        return await query
            .OrderByDescending(a => a.EjecutadoEn)
            .ThenByDescending(a => a.Id)
            .Take(Math.Clamp(limit, 1, 500))
            .ToListAsync();
    }

    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync()
    {
        return new DashboardSummaryDto
        {
            TotalPropietariosActivos = await db.Propietarios.CountAsync(p => p.Activo),
            TotalPacientesActivos = await db.Pacientes.CountAsync(p => p.Activo),
            TotalCitasProgramadas = await db.Citas.CountAsync(c => c.Estado == "PROGRAMADA"),
            TotalExpedientesClinicos = await db.ExpedientesClinicos.CountAsync(),
            TotalEventosAuditoria = await db.AuditoriaEventos.CountAsync(),
            ProximasCitas = await db.AgendaCitasVista
                .AsNoTracking()
                .Where(c => c.Estado == "PROGRAMADA")
                .OrderBy(c => c.FechaHora)
                .Take(5)
                .ToListAsync(),
            UltimosEventos = await db.AuditoriaEventos
                .AsNoTracking()
                .OrderByDescending(a => a.EjecutadoEn)
                .ThenByDescending(a => a.Id)
                .Take(6)
                .ToListAsync()
        };
    }
}
