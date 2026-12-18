using ClinicaVeterinariaHuellas.Data;
using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Common;
using Microsoft.EntityFrameworkCore;

namespace ClinicaVeterinariaHuellas.Services;

public interface IReportesService
{
    Task<ReportesDataDto> GetDataAsync(CancellationToken cancellationToken = default);
}

public sealed class ReportesService(HuellasDbContext db) : IReportesService
{
    public async Task<ReportesDataDto> GetDataAsync(CancellationToken cancellationToken = default)
    {
        var localToday = CostaRicaTimeHelper.ToCostaRicaLocal(DateTimeOffset.UtcNow).Date;
        var startOfDay = CostaRicaTimeHelper.ToUtcDateTimeOffset(DateTime.SpecifyKind(localToday, DateTimeKind.Unspecified));
        var startOfNextDay = CostaRicaTimeHelper.ToUtcDateTimeOffset(DateTime.SpecifyKind(localToday.AddDays(1), DateTimeKind.Unspecified));
        var attendanceCounts = await db.ExpedientesClinicos
            .AsNoTracking()
            .GroupBy(e => e.RegistradoEn.Date)
            .Select(g => new { Fecha = g.Key, Total = g.LongCount() })
            .OrderBy(x => x.Fecha)
            .ToListAsync(cancellationToken);

        var data = new ReportesDataDto
        {
            TotalPacientesActivos = await db.Pacientes.CountAsync(p => p.Activo, cancellationToken),
            CitasProgramadasHoy = await db.Citas.CountAsync(
                c => c.Estado == "PROGRAMADA" && c.FechaHora >= startOfDay && c.FechaHora < startOfNextDay,
                cancellationToken),
            TotalCitas = await db.Citas.CountAsync(cancellationToken),
            TotalCitasAtendidas = await db.Citas.CountAsync(c => c.Estado == "ATENDIDA", cancellationToken),
            TotalExpedientesCerrados = await db.ExpedientesClinicos.CountAsync(e => e.Cerrado, cancellationToken),
            CitasPorEstado = await db.Citas
                .AsNoTracking()
                .GroupBy(c => c.Estado)
                .Select(g => new ReportePuntoDto { Categoria = g.Key, Total = g.LongCount() })
                .ToListAsync(cancellationToken),
            CitasPorVeterinario = await db.Citas
                .AsNoTracking()
                .Join(db.Usuarios.AsNoTracking(), cita => cita.VeterinarioId, usuario => usuario.Id,
                    (cita, usuario) => new { usuario.Nombre })
                .GroupBy(x => x.Nombre)
                .Select(g => new ReportePuntoDto { Categoria = g.Key, Total = g.LongCount() })
                .ToListAsync(cancellationToken),
            PacientesPorEspecie = await db.Pacientes
                .AsNoTracking()
                .Where(p => p.Activo)
                .GroupBy(p => p.Especie)
                .Select(g => new ReportePuntoDto { Categoria = g.Key, Total = g.LongCount() })
                .ToListAsync(cancellationToken),
            AtencionesPorFecha = attendanceCounts
                .Select(x => new ReportePuntoDto
                {
                    Categoria = x.Fecha.ToString("yyyy-MM-dd"),
                    Total = x.Total
                })
                .ToList()
        };

        return data;
    }
}
