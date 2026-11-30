using System.Drawing;

namespace YukiBox.Platform.Abstractions.Shell;

/// <summary>
/// Detects the system taskbar, on any monitor.
/// </summary>
public interface ITaskbarDetector
{
    /// <summary>
    /// Returns whether a screen point is over a taskbar.
    /// </summary>
    bool IsPointOverTaskbar(Point point);
}
