namespace ClinicaVeterinariaHuellas.Repositories.Common;

public enum OperationErrorType
{
    None = 0,
    Validation = 400,
    NotFound = 404,
    Conflict = 409
}

/// <summary>Resultado estandarizado compartido por controladores MVC y Web API.</summary>
public class OperationResult<T>
{
    public bool Success { get; init; }
    public T? Data { get; init; }
    public OperationErrorType ErrorType { get; init; }
    public string? ErrorMessage { get; init; }
    public string? FieldName { get; init; }
    public string? SqlState { get; init; }

    public static OperationResult<T> Ok(T data) => new()
    {
        Success = true,
        Data = data,
        ErrorType = OperationErrorType.None
    };

    public static OperationResult<T> Fail(
        OperationErrorType errorType,
        string message,
        string? fieldName = null,
        string? sqlState = null) => new()
    {
        Success = false,
        ErrorType = errorType,
        ErrorMessage = message,
        FieldName = fieldName,
        SqlState = sqlState
    };
}
