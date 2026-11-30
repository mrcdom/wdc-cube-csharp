using Microsoft.Extensions.Hosting;

namespace Wdc.Cube.Remote.Server;

/// <summary>Looks for the sessions past their life every <see cref="RemoteOptions.CleanupInterval"/>.</summary>
internal sealed class RemoteSessionReaper(RemoteSessions sessions) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(sessions.Options.CleanupInterval, sessions.Time);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
            {
                await sessions.RemoveExpired().ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }
}
