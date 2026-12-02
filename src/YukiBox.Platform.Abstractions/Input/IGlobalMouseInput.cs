namespace YukiBox.Platform.Abstractions.Input;

/// <summary>
/// System-wide mouse input, including input directed at other applications.
/// </summary>
/// <remarks>
/// Listening starts shortly after the first handler is added and stops shortly after the last one is removed.
/// Adding and removing handlers take effect shortly after the call, so a removed handler may still be called once.
/// Events may be raised on any thread. Handlers must return quickly and decide
/// <see cref="MouseInputEventArgs.Handled"/> before returning.
/// </remarks>
public interface IGlobalMouseInput
{
    /// <summary>
    /// Occurs when the vertical mouse wheel is scrolled.
    /// </summary>
    event EventHandler<MouseInputEventArgs>? WheelScrolled;

    /// <summary>
    /// Occurs when the middle mouse button is pressed.
    /// </summary>
    event EventHandler<MouseInputEventArgs>? MiddleButtonPressed;

    /// <summary>
    /// Occurs when the middle mouse button is released.
    /// </summary>
    event EventHandler<MouseInputEventArgs>? MiddleButtonReleased;
}
