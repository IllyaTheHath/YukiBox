using CommunityToolkit.Mvvm.DependencyInjection;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using YukiBox.Desktop.Contracts.Services;
using YukiBox.Desktop.Contracts.Views;
using YukiBox.Desktop.Helpers;
using YukiBox.Desktop.Hooks;
using YukiBox.Desktop.Hosting;
using YukiBox.Desktop.Services;
using YukiBox.Desktop.ViewModels;
using YukiBox.Desktop.Views;
using YukiBox.Platform.Windows;

namespace YukiBox.Desktop;

public class AppStartup
{
    private static readonly Lazy<AppStartup> s_lazy = new(() => new AppStartup());

    public static AppStartup Instance => s_lazy.Value;

    private INavigationService _navigationService;
    private IPageService _pageService;
    private ITrayIconService _trayIconService;

    private IShellWindow _shellWindow;

    private IHost _host;

    private AppStartup()
    {
    }

    public void Initialize()
    {
        _host = BuildHost();
        Ioc.Default.ConfigureServices(_host.Services);
    }

    public async Task OnStartupAsync()
    {
        await _host.StartAsync();

        ConfigurePages();

        I18NSource.Instance.Initialize();

        _trayIconService = Ioc.Default.GetService<ITrayIconService>();
        _trayIconService.Initialize();

        HooksHelper.Instance.Initialize();
    }

    public async Task OnExitAsync()
    {
        _trayIconService?.Dispose();

        HooksHelper.Instance.Dispose();

        await _host.StopAsync();
        _host.Dispose();
    }

    public void ShowShellWindow()
    {
        if (_shellWindow is null)
        //if (!App.Current.Windows.OfType<IShellWindow>().Any())
        {
            _navigationService = Ioc.Default.GetService<INavigationService>();
            _shellWindow = Ioc.Default.GetService<IShellWindow>();
            //_shellWindow = new ShellWindow();
            _navigationService.Initialize(_shellWindow.GetNavigationFrame());
            _shellWindow.Show();
            _navigationService.NavigateTo(typeof(AboutViewModel).FullName);
        }
        else
        {
            _shellWindow.Show();
        }
    }

    public async Task ExitAsync()
    {
        await App.ExitAsync();
    }

    private static IHost BuildHost()
    {
        // No default configuration sources or logging providers: the app reads no config files
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings()
        {
            DisableDefaults = true,
            ContentRootPath = AppContext.BaseDirectory
        });

        // The last registration wins, so this replaces the default ConsoleLifetime
        builder.Services.AddSingleton<IHostLifetime, AppHostLifetime>();

        // Writes to the debugger output window, only while a debugger is attached
        builder.Logging.AddDebug();

        ConfigureServices(builder.Services);

        IHost host = builder.Build();
        return host;
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        // Configure Platform
        services.AddPlatformWindows();

        // Configure Services
        services.AddSingleton<IPageService, PageService>();
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<ITrayIconService, TrayIconService>();
        services.AddSingleton<IMediatorService, MediatorService>();
        services.AddSingleton<IFileStoreService, FileStoreService>();
        services.AddSingleton<IContentDialogService, ContentDialogService>();
        //services.AddSingleton<IConfigService, ConfigService>();

        // Configure Shell Window
        services.AddSingleton<IShellWindow, ShellWindow>();
        services.AddSingleton<ShellViewModel>();

        // Configure View & ViewModel
        services.AddSingleton<AudioEnhancementView>();
        services.AddSingleton<AudioEnhancementViewModel>();

        services.AddSingleton<AboutView>();
        services.AddSingleton<AboutViewModel>();

        services.AddSingleton<SettingView>();
        services.AddSingleton<SettingViewModel>();
    }

    private void ConfigurePages()
    {
        _pageService = Ioc.Default.GetService<IPageService>();

        _pageService.Configure<AudioEnhancementViewModel, AudioEnhancementView>();

        _pageService.Configure<AboutViewModel, AboutView>();
        _pageService.Configure<SettingViewModel, SettingView>();
    }
}
