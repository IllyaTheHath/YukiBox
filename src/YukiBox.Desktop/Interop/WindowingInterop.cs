using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

namespace YukiBox.Desktop.Interop;

internal static class AppWindowExtensions
{
    public static AppWindow GetAppWindow(this Window window)
    {
        nint windowHandle = WinRT.Interop.WindowNative.GetWindowHandle(window);
        AppWindow appWindow = GetAppWindowFromWindowHandle(windowHandle);
        return appWindow;
    }

    private static AppWindow GetAppWindowFromWindowHandle(nint windowHandle)
    {
        WindowId windowId = Win32Interop.GetWindowIdFromWindow(windowHandle);
        AppWindow appWindow = AppWindow.GetFromWindowId(windowId);
        return appWindow;
    }
}

public static class WindowExtensions
{
    public static void ShowWindow(this Window window)
    {
        AppWindow appWindow = window.GetAppWindow();
        if (appWindow is not null && !appWindow.IsVisible)
        {
            appWindow.Show();
        }
    }

    public static void HideWindow(this Window window)
    {
        AppWindow appWindow = window.GetAppWindow();
        if (appWindow is not null && appWindow.IsVisible)
        {
            appWindow.Hide();
        }
    }
}
