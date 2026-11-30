using System.ComponentModel;
using System.Runtime.InteropServices;

using Microsoft.Extensions.Logging;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using Windows.Win32.UI.WindowsAndMessaging;

using YukiBox.Platform.Abstractions.Input;

namespace YukiBox.Platform.Windows.Input;

// Uses a low-level mouse hook, installed only while there are handlers.
// The hook calls back on the thread that installed it, so until the hook gets its own thread,
// handlers must be added on a thread that pumps messages.
internal sealed class GlobalMouseInput : IGlobalMouseInput, IDisposable
{
    public event EventHandler<MouseInputEventArgs>? WheelScrolled
    {
        add => AddHandler(ref _wheelScrolled, value);
        remove => RemoveHandler(ref _wheelScrolled, value);
    }

    public event EventHandler<MouseInputEventArgs>? MiddleButtonPressed
    {
        add => AddHandler(ref _middleButtonPressed, value);
        remove => RemoveHandler(ref _middleButtonPressed, value);
    }

    public event EventHandler<MouseInputEventArgs>? MiddleButtonReleased
    {
        add => AddHandler(ref _middleButtonReleased, value);
        remove => RemoveHandler(ref _middleButtonReleased, value);
    }

    private readonly ILogger<GlobalMouseInput> _logger;
    private readonly HOOKPROC _hookProc;

    private readonly Lock _lock = new();
    private UnhookWindowsHookExSafeHandle? _hook;

    private EventHandler<MouseInputEventArgs>? _wheelScrolled;
    private EventHandler<MouseInputEventArgs>? _middleButtonPressed;
    private EventHandler<MouseInputEventArgs>? _middleButtonReleased;

    public GlobalMouseInput(ILogger<GlobalMouseInput> logger)
    {
        _logger = logger;
        // Kept for the lifetime of this object, so the native callback never outlives its delegate
        _hookProc = MouseProc;
    }

    public void Dispose()
    {
        lock (_lock)
        {
            UninstallHook();
        }
    }

    private static MouseInputEventArgs CreateEventArgs(uint message, LPARAM lParam)
    {
        MSLLHOOKSTRUCT mouseInfo = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);

        double wheelNotches = 0;
        if (message == PInvoke.WM_MOUSEWHEEL)
        {
            // The high word of mouseData is the signed wheel delta, WHEEL_DELTA per standard notch
            short wheelDelta = (short)(mouseInfo.mouseData >> 16);
            wheelNotches = (double)wheelDelta / PInvoke.WHEEL_DELTA;
        }

        MouseInputEventArgs args = new(mouseInfo.pt, wheelNotches, GetModifierKeys());
        return args;
    }

    private static ModifierKeys GetModifierKeys()
    {
        ModifierKeys modifiers = ModifierKeys.None;
        if (IsKeyDown(VIRTUAL_KEY.VK_CONTROL))
        {
            modifiers |= ModifierKeys.Control;
        }

        if (IsKeyDown(VIRTUAL_KEY.VK_SHIFT))
        {
            modifiers |= ModifierKeys.Shift;
        }

        return modifiers;
    }

    private static bool IsKeyDown(VIRTUAL_KEY key)
    {
        short state = PInvoke.GetAsyncKeyState((int)key);
        bool isDown = (state & 0x8000) != 0;
        return isDown;
    }

    private void AddHandler(ref EventHandler<MouseInputEventArgs>? handlers, EventHandler<MouseInputEventArgs>? value)
    {
        lock (_lock)
        {
            handlers += value;
            UpdateHook();
        }
    }

    private void RemoveHandler(ref EventHandler<MouseInputEventArgs>? handlers, EventHandler<MouseInputEventArgs>? value)
    {
        lock (_lock)
        {
            handlers -= value;
            UpdateHook();
        }
    }

    private void UpdateHook()
    {
        bool hasHandlers = _wheelScrolled is not null || _middleButtonPressed is not null || _middleButtonReleased is not null;
        if (hasHandlers && _hook is null)
        {
            InstallHook();
        }
        else if (!hasHandlers && _hook is not null)
        {
            UninstallHook();
        }
    }

    private void InstallHook()
    {
        // Low-level hooks are not injected into other processes, but SetWindowsHookEx still needs a module; use the exe
        using FreeLibrarySafeHandle module = PInvoke.GetModuleHandle((string?)null);
        UnhookWindowsHookExSafeHandle hook = PInvoke.SetWindowsHookEx(WINDOWS_HOOK_ID.WH_MOUSE_LL, _hookProc, module, 0);
        if (hook.IsInvalid)
        {
            int error = Marshal.GetLastPInvokeError();
            hook.Dispose();
            throw new Win32Exception(error);
        }

        _hook = hook;
    }

    private void UninstallHook()
    {
        _hook?.Dispose();
        _hook = null;
    }

    private LRESULT MouseProc(int nCode, WPARAM wParam, LPARAM lParam)
    {
        if (nCode == PInvoke.HC_ACTION && TryHandle((uint)wParam, lParam))
        {
            // A nonzero return value stops the message from reaching the rest of the hook chain and the target window
            LRESULT handled = new(1);
            return handled;
        }

        LRESULT result = PInvoke.CallNextHookEx(null, nCode, wParam, lParam);
        return result;
    }

    private bool TryHandle(uint message, LPARAM lParam)
    {
        EventHandler<MouseInputEventArgs>? handler = message switch
        {
            PInvoke.WM_MBUTTONDOWN => _middleButtonPressed,
            PInvoke.WM_MBUTTONUP => _middleButtonReleased,
            PInvoke.WM_MOUSEWHEEL => _wheelScrolled,
            _ => null,
        };
        if (handler is null)
        {
            return false;
        }

        try
        {
            MouseInputEventArgs args = CreateEventArgs(message, lParam);
            handler(this, args);
            return args.Handled;
        }
        catch (Exception ex)
        {
            // An exception escaping into the native callback would terminate the process, so log it and let the input through
            _logger.LogError(ex, "A mouse input handler failed");
            return false;
        }
    }
}
