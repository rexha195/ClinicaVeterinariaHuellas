using ClinicaVeterinariaHuellas.Models;

namespace ClinicaVeterinariaHuellas.Repositories.Interfaces;

public interface IAuditoriaRepository
{
    Task<List<AuditoriaEvento>> ListAsync(string? tablaAfectada = null, string? operacion = null, int limit = 200);
    Task<DashboardSummaryDto> GetDashboardSummaryAsync();
}
