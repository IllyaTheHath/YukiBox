using System.Runtime.InteropServices;

using Windows.Win32;
using Windows.Win32.UI.Input.KeyboardAndMouse;

using YukiBox.Platform.Abstractions.Audio;

namespace YukiBox.Platform.Windows.Audio;

// Sends the volume media keys, so Windows applies the change and shows its own volume flyout
internal sealed class VolumeController : IVolumeController
{
    // Windows changes the volume by 2% for each volume key press
    private const int VolumeKeyStep = 2;

    public int MinimumStep => VolumeKeyStep;

    public void IncreaseVolume(int percentagePoints)
    {
        PressVolumeKey(VIRTUAL_KEY.VK_VOLUME_UP, percentagePoints);
    }

    public void DecreaseVolume(int percentagePoints)
    {
        PressVolumeKey(VIRTUAL_KEY.VK_VOLUME_DOWN, percentagePoints);
    }

    public void ToggleMute()
    {
        SendKeyPress(VIRTUAL_KEY.VK_VOLUME_MUTE);
    }

    private static void PressVolumeKey(VIRTUAL_KEY key, int percentagePoints)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(percentagePoints);

        int keyPresses = percentagePoints / VolumeKeyStep;
        for (int i = 0; i < keyPresses; i++)
        {
            SendKeyPress(key);
        }
    }

    private static void SendKeyPress(VIRTUAL_KEY key)
    {
        var keyDown = new INPUT();
        keyDown.type = INPUT_TYPE.INPUT_KEYBOARD;
        keyDown.Anonymous.ki = new KEYBDINPUT()
        {
            wVk = key
        };

        var keyUp = new INPUT();
        keyUp.type = INPUT_TYPE.INPUT_KEYBOARD;
        keyUp.Anonymous.ki = new KEYBDINPUT()
        {
            wVk = key,
            dwFlags = KEYBD_EVENT_FLAGS.KEYEVENTF_KEYUP
        };

        Span<INPUT> inputs = [keyDown, keyUp];
        PInvoke.SendInput(inputs, Marshal.SizeOf<INPUT>());
    }
}
