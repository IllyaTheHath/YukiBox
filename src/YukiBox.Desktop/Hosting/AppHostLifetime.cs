using Microsoft.Extensions.Hosting;

namespace YukiBox.Desktop.Hosting;

// Replaces the default ConsoleLifetime: the WinUI app owns the process and starts and stops the host itself,
// so there is nothing to wait for before starting and no console or process events to listen to
internal sealed class AppHostLifetime : IHostLifetime
{
    public Task WaitForStartAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
