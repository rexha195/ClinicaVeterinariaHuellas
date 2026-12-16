using ClinicaVeterinariaHuellas.Models;
using ClinicaVeterinariaHuellas.Repositories.Common;

namespace ClinicaVeterinariaHuellas.Repositories.Interfaces;

public interface IUsuarioRepository
{
    Task<List<UsuarioDto>> ListAsync(string? search = null, string? rol = null, bool? activo = null);
    Task<UsuarioDto?> GetByIdAsync(int id);
    Task<OperationResult<UsuarioDto>> CreateAsync(UsuarioFormModel model);
    Task<OperationResult<UsuarioDto>> UpdateAsync(int id, UsuarioFormModel model);
    Task<OperationResult<UsuarioDto>> SetActivoAsync(int id, bool activo);
}
