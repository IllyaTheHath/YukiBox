using YukiBox.Desktop.Helpers;
using YukiBox.Platform.Abstractions.Audio;
using YukiBox.Platform.Abstractions.Input;
using YukiBox.Platform.Abstractions.Shell;

namespace YukiBox.Desktop.Hooks;

public class WheelVolumeHookHelper : HookHelperBase
{
    private bool _isWheelVolumeEnabled;

    public bool IsWheelVolumeEnabled
    {
        get => _isWheelVolumeEnabled;
        set
        {
            _isWheelVolumeEnabled = value;
            UpdateIsEnabled();
        }
    }

    public int VolumeStep { get; set; }

    public bool IsReversed { get; set; }

    public bool IsModifierEnabled { get; set; }

    public int ShiftMultiplier { get; set; }

    private bool _isMiddleClickMuteEnabled;

    public bool IsMiddleClickMuteEnabled
    {
        get => _isMiddleClickMuteEnabled;
        set
        {
            _isMiddleClickMuteEnabled = value;
            UpdateIsEnabled();
        }
    }

    private readonly IGlobalMouseInput _mouseInput;
    private readonly ITaskbarDetector _taskbarDetector;
    private readonly IVolumeController _volumeController;

    private bool _isMiddleButtonDownHandled;

    public WheelVolumeHookHelper(
        IGlobalMouseInput mouseInput,
        ITaskbarDetector taskbarDetector,
        IVolumeController volumeController)
    {
        _mouseInput = mouseInput;
        _taskbarDetector = taskbarDetector;
        _volumeController = volumeController;
    }

    public override void Initialize()
    {
        VolumeStep = ConfigHelper.CurrentConfig.AudioEnhancement.WheelVolumeStep;
        IsReversed = ConfigHelper.CurrentConfig.AudioEnhancement.WheelVolumeReverse;
        IsModifierEnabled = ConfigHelper.CurrentConfig.AudioEnhancement.WheelVolumeModifierEnable;
        ShiftMultiplier = ConfigHelper.CurrentConfig.AudioEnhancement.WheelVolumeShiftMultiplier;
        IsWheelVolumeEnabled = ConfigHelper.CurrentConfig.AudioEnhancement.WheelVolumeEnable;
        IsMiddleClickMuteEnabled = ConfigHelper.CurrentConfig.AudioEnhancement.MiddleClickMuteEnable;
    }

    protected override void OnEnabled()
    {
        _mouseInput.WheelScrolled += MouseWheel;
        _mouseInput.MiddleButtonPressed += MouseMiddleButtonDown;
        _mouseInput.MiddleButtonReleased += MouseMiddleButtonUp;
    }

    protected override void OnDisabled()
    {
        _mouseInput.WheelScrolled -= MouseWheel;
        _mouseInput.MiddleButtonPressed -= MouseMiddleButtonDown;
        _mouseInput.MiddleButtonReleased -= MouseMiddleButtonUp;
        _isMiddleButtonDownHandled = false;
    }

    private void MouseWheel(object sender, MouseInputEventArgs e)
    {
        bool shouldAction = IsWheelVolumeEnabled && _taskbarDetector.IsPointOverTaskbar(e.Position);
        if (shouldAction)
        {
            // Treat each event as at most one notch so wheel acceleration from the driver cannot jump the volume
            bool isFullNotch = Math.Abs(e.WheelNotches) >= 1;
            if (isFullNotch)
            {
                bool up = (e.WheelNotches > 0) != IsReversed;
                int step = GetCurrentVolumeStep(e.Modifiers);
                if (up)
                {
                    _volumeController.IncreaseVolume(step);
                }
                else
                {
                    _volumeController.DecreaseVolume(step);
                }
            }

            e.Handled = true;
        }
    }

    private void MouseMiddleButtonDown(object sender, MouseInputEventArgs e)
    {
        bool shouldAction = IsMiddleClickMuteEnabled && _taskbarDetector.IsPointOverTaskbar(e.Position);
        if (shouldAction)
        {
            _volumeController.ToggleMute();
            e.Handled = true;
        }

        _isMiddleButtonDownHandled = shouldAction;
    }

    private void MouseMiddleButtonUp(object sender, MouseInputEventArgs e)
    {
        // Swallow the matching button up as well, otherwise the taskbar may still treat it as a middle click
        if (_isMiddleButtonDownHandled)
        {
            _isMiddleButtonDownHandled = false;
            e.Handled = true;
        }
    }

    private void UpdateIsEnabled()
    {
        IsEnabled = IsWheelVolumeEnabled || IsMiddleClickMuteEnabled;
    }

    private int GetCurrentVolumeStep(ModifierKeys modifiers)
    {
        if (!IsModifierEnabled)
        {
            return VolumeStep;
        }

        if (modifiers.HasFlag(ModifierKeys.Control))
        {
            return _volumeController.MinimumStep;
        }

        if (modifiers.HasFlag(ModifierKeys.Shift))
        {
            int fastStep = VolumeStep * ShiftMultiplier;
            return fastStep;
        }

        return VolumeStep;
    }
}
