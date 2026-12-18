using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaVeterinariaHuellas.Controllers.Api;

[ApiController]
[AllowAnonymous]
[Route("api/health")]
public class HealthApiController(IHealthRepository healthRepository) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var (healthy, message) = await healthRepository.CheckDatabaseConnectionAsync(cancellationToken);
        var payload = new
        {
            status = healthy ? "Healthy" : "Unhealthy",
            database = "PostgreSQL",
            connected = healthy,
            message,
            timestampUtc = DateTimeOffset.UtcNow
        };

        return healthy ? Ok(payload) : StatusCode(StatusCodes.Status503ServiceUnavailable, payload);
    }
}
