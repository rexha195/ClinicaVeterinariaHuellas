using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Common;

namespace ClinicaVeterinariaHuellas.Repositories.Interfaces;

public interface IPacienteRepository
{
    Task<List<PacienteDto>> ListAsync(string? search = null, bool? activo = null, int? propietarioId = null);
    Task<PacienteDto?> GetByIdAsync(int id);
    Task<OperationResult<PacienteDto>> CreateAsync(PacienteFormModel model);
    Task<OperationResult<PacienteDto>> UpdateAsync(int id, PacienteFormModel model);
    Task<OperationResult<PacienteDto>> SetActivoAsync(int id, bool activo);
}
