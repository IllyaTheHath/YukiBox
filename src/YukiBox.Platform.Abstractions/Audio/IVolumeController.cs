namespace YukiBox.Platform.Abstractions.Audio;

/// <summary>
/// Controls the volume of the default audio output device.
/// </summary>
public interface IVolumeController
{
    /// <summary>
    /// Gets the smallest volume change, in percentage points, that the platform can make.
    /// </summary>
    int MinimumStep { get; }

    /// <summary>
    /// Raises the volume by a number of percentage points (for example, 4 turns 56% into 60%),
    /// rounded down to a multiple of <see cref="MinimumStep"/>.
    /// </summary>
    void IncreaseVolume(int percentagePoints);

    /// <summary>
    /// Lowers the volume by a number of percentage points, rounded down to a multiple of <see cref="MinimumStep"/>.
    /// </summary>
    void DecreaseVolume(int percentagePoints);

    /// <summary>
    /// Mutes the device if it is unmuted, and unmutes it otherwise.
    /// </summary>
    void ToggleMute();
}
