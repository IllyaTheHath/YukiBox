using System.Diagnostics;
using System.Reflection;

using CommunityToolkit.Mvvm.DependencyInjection;

using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;

namespace YukiBox.Desktop;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    public const string AppName = "YukiBox.Desktop";
    public const string AppDisplayName = "YukiBox";
    public const string AppUuid = "B19A8370-3BD2-452F-851D-7A0058EC35AC";

    public static bool Exiting { get; private set; }

    public static string AppVersion => Assembly.GetExecutingAssembly().GetName().Version.ToString();

    public App()
    {
        AppActivationArguments appArgs = AppInstance.GetCurrent().GetActivatedEventArgs();
        AppInstance instance = AppInstance.FindOrRegisterForKey(AppUuid);
        if (!instance.IsCurrent)
        {
            instance.RedirectActivationToAsync(appArgs).GetResults();
            Process.GetCurrentProcess().Kill();
            return;
        }

        InitializeComponent();

        AppStartup.Instance.Initialize();
    }

    /// <summary>
    /// Stops the app's services and the host, then exits the application.
    /// </summary>
    public static async Task ExitAsync()
    {
        if (Exiting)
        {
            return;
        }

        Exiting = true;
        try
        {
            await AppStartup.Instance.OnExitAsync();
        }
        catch (Exception ex)
        {
            Ioc.Default.GetRequiredService<ILogger<App>>().LogError(ex, "Failed to shut down cleanly");
        }
        finally
        {
            App.Current.Exit();
        }
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        base.OnLaunched(args);

        try
        {
            await AppStartup.Instance.OnStartupAsync();
        }
        catch (Exception ex)
        {
            // Exit rather than leave a half-started tray app running
            Ioc.Default.GetRequiredService<ILogger<App>>().LogCritical(ex, "Failed to start");
            await ExitAsync();
        }
    }
}
