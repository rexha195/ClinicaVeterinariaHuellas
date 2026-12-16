using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Common;

namespace ClinicaVeterinariaHuellas.Repositories.Interfaces;

public interface IPropietarioRepository
{
    Task<List<PropietarioDto>> ListAsync(string? search = null, bool? activo = true);
    Task<PropietarioDto?> GetByIdAsync(int id);
    Task<OperationResult<PropietarioDto>> CreateAsync(PropietarioFormModel model);
    Task<OperationResult<PropietarioDto>> UpdateAsync(int id, PropietarioFormModel model);
    Task<OperationResult<PropietarioDto>> SetActivoAsync(int id, bool activo);
}
