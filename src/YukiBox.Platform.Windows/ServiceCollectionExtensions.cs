using Microsoft.Extensions.DependencyInjection;

using YukiBox.Platform.Abstractions.Audio;
using YukiBox.Platform.Abstractions.Input;
using YukiBox.Platform.Abstractions.Shell;
using YukiBox.Platform.Windows.Audio;
using YukiBox.Platform.Windows.Input;
using YukiBox.Platform.Windows.Shell;

namespace YukiBox.Platform.Windows;

/// <summary>
/// Registers the Windows implementations of the platform abstractions.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds the Windows platform services.
    /// </summary>
    public static IServiceCollection AddPlatformWindows(this IServiceCollection services)
    {
        // One instance serves the input events and runs the hook thread for the lifetime of the host
        services.AddSingleton<GlobalMouseInput>();
        services.AddSingleton<IGlobalMouseInput>(static serviceProvider => serviceProvider.GetRequiredService<GlobalMouseInput>());
        services.AddHostedService(static serviceProvider => serviceProvider.GetRequiredService<GlobalMouseInput>());
        services.AddSingleton<ITaskbarDetector, TaskbarDetector>();
        services.AddSingleton<IVolumeController, VolumeController>();
        return services;
    }
}
