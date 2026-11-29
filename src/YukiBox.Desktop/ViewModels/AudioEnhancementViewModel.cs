using YukiBox.Desktop.Helpers;
using YukiBox.Desktop.Hooks;

namespace YukiBox.Desktop.ViewModels;

public class AudioEnhancementViewModel : ViewModelBase
{
    private bool _enableWheelVolume;

    public bool EnableWheelVolume
    {
        get => _enableWheelVolume;
        set
        {
            if (SetProperty(ref _enableWheelVolume, value))
            {
                ConfigHelper.CurrentConfig.AudioEnhancement.WheelVolumeEnable = value;
                HooksHelper.Instance.WheelVolumeHookHelper.IsWheelVolumeEnabled = value;
                OnPropertyChanged(nameof(IsWheelVolumeModifierAvailable));
            }
        }
    }

    private double _wheelVolumeStep;

    public double WheelVolumeStep
    {
        get => _wheelVolumeStep;
        set
        {
            if (SetProperty(ref _wheelVolumeStep, value))
            {
                int step = (int)value;
                ConfigHelper.CurrentConfig.AudioEnhancement.WheelVolumeStep = step;
                HooksHelper.Instance.WheelVolumeHookHelper.VolumeStep = step;
            }
        }
    }

    private bool _reverseWheelVolume;

    public bool ReverseWheelVolume
    {
        get => _reverseWheelVolume;
        set
        {
            if (SetProperty(ref _reverseWheelVolume, value))
            {
                ConfigHelper.CurrentConfig.AudioEnhancement.WheelVolumeReverse = value;
                HooksHelper.Instance.WheelVolumeHookHelper.IsReversed = value;
            }
        }
    }

    private bool _enableWheelVolumeModifier;

    public bool EnableWheelVolumeModifier
    {
        get => _enableWheelVolumeModifier;
        set
        {
            if (SetProperty(ref _enableWheelVolumeModifier, value))
            {
                ConfigHelper.CurrentConfig.AudioEnhancement.WheelVolumeModifierEnable = value;
                HooksHelper.Instance.WheelVolumeHookHelper.IsModifierEnabled = value;
                OnPropertyChanged(nameof(IsWheelVolumeModifierAvailable));
            }
        }
    }

    public bool IsWheelVolumeModifierAvailable => EnableWheelVolume && EnableWheelVolumeModifier;

    private double _wheelVolumeShiftMultiplier;

    public double WheelVolumeShiftMultiplier
    {
        get => _wheelVolumeShiftMultiplier;
        set
        {
            if (SetProperty(ref _wheelVolumeShiftMultiplier, value))
            {
                int multiplier = (int)value;
                ConfigHelper.CurrentConfig.AudioEnhancement.WheelVolumeShiftMultiplier = multiplier;
                HooksHelper.Instance.WheelVolumeHookHelper.ShiftMultiplier = multiplier;
            }
        }
    }

    private bool _enableMiddleClickMute;

    public bool EnableMiddleClickMute
    {
        get => _enableMiddleClickMute;
        set
        {
            if (SetProperty(ref _enableMiddleClickMute, value))
            {
                ConfigHelper.CurrentConfig.AudioEnhancement.MiddleClickMuteEnable = value;
                HooksHelper.Instance.WheelVolumeHookHelper.IsMiddleClickMuteEnabled = value;
            }
        }
    }

    public AudioEnhancementViewModel()
    {
        _enableWheelVolume = ConfigHelper.CurrentConfig.AudioEnhancement.WheelVolumeEnable;
        _wheelVolumeStep = ConfigHelper.CurrentConfig.AudioEnhancement.WheelVolumeStep;
        _reverseWheelVolume = ConfigHelper.CurrentConfig.AudioEnhancement.WheelVolumeReverse;
        _enableWheelVolumeModifier = ConfigHelper.CurrentConfig.AudioEnhancement.WheelVolumeModifierEnable;
        _wheelVolumeShiftMultiplier = ConfigHelper.CurrentConfig.AudioEnhancement.WheelVolumeShiftMultiplier;
        _enableMiddleClickMute = ConfigHelper.CurrentConfig.AudioEnhancement.MiddleClickMuteEnable;
    }
}
