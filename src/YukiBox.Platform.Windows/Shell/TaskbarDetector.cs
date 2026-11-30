using System.Drawing;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

using YukiBox.Platform.Abstractions.Shell;

namespace YukiBox.Platform.Windows.Shell;

internal sealed class TaskbarDetector : ITaskbarDetector
{
    private const string TaskbarClassName = "Shell_TrayWnd";
    private const string SecondaryTaskbarClassName = "Shell_SecondaryTrayWnd";

    public bool IsPointOverTaskbar(Point point)
    {
        HWND hwnd = PInvoke.WindowFromPoint(point);
        if (hwnd == HWND.Null)
        {
            return false;
        }

        HWND rootHwnd = PInvoke.GetAncestor(hwnd, GET_ANCESTOR_FLAGS.GA_ROOT);
        Span<char> buffer = stackalloc char[256];
        int length = PInvoke.GetClassName(rootHwnd, buffer);
        string className = new(buffer[..length]);
        bool isTaskbar = className is TaskbarClassName or SecondaryTaskbarClassName;
        return isTaskbar;
    }
}
