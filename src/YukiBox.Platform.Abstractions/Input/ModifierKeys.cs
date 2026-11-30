namespace YukiBox.Platform.Abstractions.Input;

/// <summary>
/// Modifier keys held during an input event.
/// </summary>
[Flags]
public enum ModifierKeys
{
    /// <summary>
    /// No modifier key.
    /// </summary>
    None = 0,

    /// <summary>
    /// The Control key.
    /// </summary>
    Control = 1,

    /// <summary>
    /// The Shift key.
    /// </summary>
    Shift = 2,
}
