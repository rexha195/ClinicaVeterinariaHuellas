using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ClinicaVeterinariaHuellas.Controllers.Api;

[AttributeUsage(AttributeTargets.Method)]
public sealed class ApiWriteAuthorizeAttribute : TypeFilterAttribute
{
    public ApiWriteAuthorizeAttribute(string roles) : base(typeof(ApiWriteAuthorizationFilter))
    {
        Arguments = [roles];
    }
}

public sealed class ApiWriteAuthorizationFilter(IConfiguration configuration, string roles) : IAsyncAuthorizationFilter
{
    private readonly string[] allowedRoles = roles.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    public Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var principal = context.HttpContext.User;
        if (principal.Identity?.IsAuthenticated == true && allowedRoles.Any(principal.IsInRole))
        {
            return Task.CompletedTask;
        }

        var expectedKey = configuration["Security:ApiKey"];
        var keyRole = configuration["Security:ApiKeyRole"];
        var suppliedKey = context.HttpContext.Request.Headers["X-Api-Key"].ToString();
        if (!string.IsNullOrEmpty(expectedKey) &&
            !string.IsNullOrEmpty(suppliedKey) &&
            CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expectedKey), Encoding.UTF8.GetBytes(suppliedKey)) &&
            !string.IsNullOrWhiteSpace(keyRole) &&
            allowedRoles.Contains(keyRole, StringComparer.OrdinalIgnoreCase))
        {
            context.HttpContext.Items["ApiKeyRole"] = keyRole;
            return Task.CompletedTask;
        }

        context.Result = principal.Identity?.IsAuthenticated == true
            ? new ForbidResult()
            : new UnauthorizedObjectResult(new { error = "Se requiere una sesión autenticada con rol autorizado o X-Api-Key con Security:ApiKeyRole permitido." });
        return Task.CompletedTask;
    }
}
