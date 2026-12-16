using ClinicaVeterinariaHuellas.Data;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ClinicaVeterinariaHuellas.Repositories.Context;

public class HealthRepository(HuellasDbContext db) : IHealthRepository
{
    public async Task<(bool Healthy, string Message)> CheckDatabaseConnectionAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await db.Database.ExecuteSqlRawAsync("SELECT 1;", cancellationToken);
            return (true, "Conexión activa con PostgreSQL (clinica_veterinaria_huellas).");
        }
        catch (Exception ex)
        {
            return (false, $"Error de conexión con PostgreSQL: {ex.Message}");
        }
    }
}
