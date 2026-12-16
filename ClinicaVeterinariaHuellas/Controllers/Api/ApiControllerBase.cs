using ClinicaVeterinariaHuellas.Repositories.Common;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaVeterinariaHuellas.Controllers.Api;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected IActionResult MapError<T>(OperationResult<T> result)
    {
        var payload = new
        {
            error = result.ErrorMessage,
            field = result.FieldName,
            sqlState = result.SqlState
        };

        return result.ErrorType switch
        {
            OperationErrorType.NotFound => NotFound(payload),
            OperationErrorType.Conflict => Conflict(payload),
            _ => BadRequest(payload)
        };
    }
}
