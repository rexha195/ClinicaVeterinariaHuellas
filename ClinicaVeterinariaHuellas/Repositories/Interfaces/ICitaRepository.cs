using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Common;

namespace ClinicaVeterinariaHuellas.Repositories.Interfaces;

public interface ICitaRepository
{
    Task<List<AgendaCitaVista>> ListAgendaAsync(int? pacienteId = null, int? veterinarioId = null, string? estado = null);
    Task<AgendaCitaVista?> GetAgendaByIdAsync(int id);
    Task<List<AgendaCitaVista>> ListCitasSinExpedienteAsync();
    Task<OperationResult<AgendaCitaVista>> CreateAsync(CitaCreateModel model);
    Task<OperationResult<AgendaCitaVista>> UpdateAsync(int id, CitaUpdateModel model);
    Task<OperationResult<AgendaCitaVista>> CambiarEstadoAsync(int id, string nuevoEstado);
}
