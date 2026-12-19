using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ClinicaVeterinariaHuellas.Services;

[Authorize(Roles = "ADMINISTRADOR,VETERINARIO,RECEPCION,READONLY")]
public sealed class ClinicaHub : Hub
{
}

public interface IReportesRealtimeNotifier
{
    Task NotifyChangedAsync(CancellationToken cancellationToken = default);
}

public sealed class ReportesRealtimeNotifier(IHubContext<ClinicaHub> hub) : IReportesRealtimeNotifier
{
    public Task NotifyChangedAsync(CancellationToken cancellationToken = default) =>
        hub.Clients.All.SendAsync("ReporteActualizado", cancellationToken);
}
