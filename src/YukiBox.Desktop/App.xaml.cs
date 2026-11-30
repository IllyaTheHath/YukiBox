using System.Reflection;

using CommunityToolkit.Mvvm.DependencyInjection;

using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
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
            // Only one instance runs: a later launch hands its activation to the running instance and exits
            AppInstance mainInstance = AppInstance.FindOrRegisterForKey(AppUuid);
            if (!mainInstance.IsCurrent)
            {
                await mainInstance.RedirectActivationToAsync(AppInstance.GetCurrent().GetActivatedEventArgs());
                Exit();
                return;
            }

            await AppStartup.Instance.OnStartupAsync();

            // Redirected activations arrive on a background thread
            DispatcherQueue dispatcherQueue = DispatcherQueue.GetForCurrentThread();
            mainInstance.Activated += (_, _) => dispatcherQueue.TryEnqueue(ShowShellWindowIfRunning);
        }
        catch (Exception ex)
        {
            // Exit rather than leave a half-started tray app running
            Ioc.Default.GetRequiredService<ILogger<App>>().LogCritical(ex, "Failed to start");
            await ExitAsync();
        }
    }

    private static void ShowShellWindowIfRunning()
    {
        // An activation can arrive while the app is shutting down
        if (!Exiting)
        {
            AppStartup.Instance.ShowShellWindow();
        }
    }
}
