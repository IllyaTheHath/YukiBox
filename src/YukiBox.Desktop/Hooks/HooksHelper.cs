using CommunityToolkit.Mvvm.DependencyInjection;

using YukiBox.Platform.Abstractions.Audio;
using YukiBox.Platform.Abstractions.Input;
using YukiBox.Platform.Abstractions.Shell;

namespace YukiBox.Desktop.Hooks;

internal class HooksHelper
{
    private static readonly Lazy<HooksHelper> s_lazy = new(() => new HooksHelper());

    public static HooksHelper Instance => s_lazy.Value;

    public WheelVolumeHookHelper WheelVolumeHookHelper { get; private set; }

    private HooksHelper()
    {
    }

    public void Initialize()
    {
        // Resolved from the container until the hooks become hosted services
        WheelVolumeHookHelper = new WheelVolumeHookHelper(
            Ioc.Default.GetRequiredService<IGlobalMouseInput>(),
            Ioc.Default.GetRequiredService<ITaskbarDetector>(),
            Ioc.Default.GetRequiredService<IVolumeController>());
        WheelVolumeHookHelper.Initialize();
    }

    public void Dispose()
    {
        // Removing the last mouse input handler also removes the hook
        WheelVolumeHookHelper.IsEnabled = false;
    }
}
