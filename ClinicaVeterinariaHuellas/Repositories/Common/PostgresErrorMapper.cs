using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ClinicaVeterinariaHuellas.Repositories.Common;

/// <summary>Traduce excepciones de PostgreSQL/Npgsql y valida payloads JSONB de forma uniforme.</summary>
public static class PostgresErrorMapper
{
    public static PostgresException? FindPostgresException(Exception ex)
    {
        var current = ex;
        while (current is not null)
        {
            if (current is PostgresException pgEx)
            {
                return pgEx;
            }
            current = current.InnerException;
        }
        return null;
    }

    public static OperationResult<T> MapException<T>(Exception ex, IReadOnlyDictionary<string, (string Field, string Message)>? uniqueConstraintMap = null)
    {
        var pgEx = FindPostgresException(ex);
        if (pgEx is null)
        {
            return OperationResult<T>.Fail(OperationErrorType.Validation, ex.Message);
        }

        switch (pgEx.SqlState)
        {
            case PostgresErrorCodes.UniqueViolation:
                if (uniqueConstraintMap is not null &&
                    !string.IsNullOrWhiteSpace(pgEx.ConstraintName) &&
                    uniqueConstraintMap.TryGetValue(pgEx.ConstraintName, out var mapped))
                {
                    return OperationResult<T>.Fail(OperationErrorType.Conflict, mapped.Message, mapped.Field, pgEx.SqlState);
                }
                return OperationResult<T>.Fail(
                    OperationErrorType.Conflict,
                    $"Ya existe un registro con un valor único duplicado ({pgEx.ConstraintName ?? "restricción única"}).",
                    sqlState: pgEx.SqlState);

            case PostgresErrorCodes.RaiseException: // P0001 desde triggers de negocio
                return OperationResult<T>.Fail(
                    OperationErrorType.Conflict,
                    pgEx.MessageText,
                    sqlState: pgEx.SqlState);

            case PostgresErrorCodes.ForeignKeyViolation: // 23503
                return OperationResult<T>.Fail(
                    OperationErrorType.Validation,
                    $"Referencia inválida: el registro relacionado no existe o no puede modificarse ({pgEx.ConstraintName ?? "FK"}).",
                    sqlState: pgEx.SqlState);

            case PostgresErrorCodes.CheckViolation: // 23514
                return OperationResult<T>.Fail(
                    OperationErrorType.Validation,
                    $"Los datos incumplen una regla de validación de la base de datos ({pgEx.ConstraintName ?? "CHECK"}).",
                    sqlState: pgEx.SqlState);

            case PostgresErrorCodes.NotNullViolation: // 23502
                return OperationResult<T>.Fail(
                    OperationErrorType.Validation,
                    $"Falta un campo obligatorio ({pgEx.ColumnName ?? "NOT NULL"}).",
                    pgEx.ColumnName,
                    pgEx.SqlState);

            default:
                return OperationResult<T>.Fail(
                    OperationErrorType.Validation,
                    pgEx.MessageText,
                    sqlState: pgEx.SqlState);
        }
    }

    public static bool TryValidateJsonObject(string? jsonText, string fieldLabel, out string normalizedJson, out string errorMessage)
    {
        if (string.IsNullOrWhiteSpace(jsonText))
        {
            normalizedJson = "{}";
            errorMessage = string.Empty;
            return true;
        }

        try
        {
            using var doc = JsonDocument.Parse(jsonText);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                normalizedJson = string.Empty;
                errorMessage = $"{fieldLabel} debe ser un objeto JSON válido con llaves {{...}}; no se permiten arreglos [...] ni valores simples.";
                return false;
            }

            normalizedJson = JsonSerializer.Serialize(doc.RootElement);
            errorMessage = string.Empty;
            return true;
        }
        catch (JsonException)
        {
            normalizedJson = string.Empty;
            errorMessage = $"La sintaxis JSON de {fieldLabel} no es válida. Verifique comillas, llaves y comas.";
            return false;
        }
    }
}
