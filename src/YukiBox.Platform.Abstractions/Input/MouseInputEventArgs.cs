using System.Drawing;

namespace YukiBox.Platform.Abstractions.Input;

/// <summary>
/// Provides data for <see cref="IGlobalMouseInput"/> events.
/// </summary>
public sealed class MouseInputEventArgs : EventArgs
{
    /// <summary>
    /// Gets the cursor position in screen coordinates, in the same coordinate space that
    /// <see cref="YukiBox.Platform.Abstractions.Shell.ITaskbarDetector"/> expects.
    /// </summary>
    public Point Position { get; }

    /// <summary>
    /// Gets the wheel movement in notches: positive away from the user, 1.0 for one standard notch,
    /// fractions from high-resolution wheels, and 0 for button events.
    /// </summary>
    public double WheelNotches { get; }

    /// <summary>
    /// Gets the modifier keys held when the event occurred.
    /// </summary>
    public ModifierKeys Modifiers { get; }

    /// <summary>
    /// Gets or sets a value indicating whether the event should be kept from other applications.
    /// Ignored where the platform cannot block input.
    /// </summary>
    public bool Handled { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="MouseInputEventArgs"/> class.
    /// </summary>
    public MouseInputEventArgs(
        Point position,
        double wheelNotches,
        ModifierKeys modifiers)
    {
        Position = position;
        WheelNotches = wheelNotches;
        Modifiers = modifiers;
    }
}
