namespace ClinicaVeterinariaHuellas.Repositories.Interfaces;

public interface IHealthRepository
{
    Task<(bool Healthy, string Message)> CheckDatabaseConnectionAsync(CancellationToken cancellationToken = default);
}
