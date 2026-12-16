using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Common;

namespace ClinicaVeterinariaHuellas.Repositories.Interfaces;

public interface IExpedienteRepository
{
    Task<List<HistorialExpedienteVista>> ListHistorialAsync(int? pacienteId = null, int? veterinarioId = null, bool? cerrado = null);
    Task<HistorialExpedienteVista?> GetByIdAsync(int id);
    Task<OperationResult<HistorialExpedienteVista>> CreateAsync(ExpedienteFormModel model);
    Task<OperationResult<HistorialExpedienteVista>> UpdateAsync(int id, ExpedienteFormModel model);
    Task<OperationResult<bool>> DeleteAsync(int id);
}
