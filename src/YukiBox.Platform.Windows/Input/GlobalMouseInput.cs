using System.ComponentModel;
using System.Runtime.InteropServices;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using Windows.System;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using Windows.Win32.UI.WindowsAndMessaging;

using YukiBox.Platform.Abstractions.Input;

namespace YukiBox.Platform.Windows.Input;

// Uses a low-level mouse hook, installed only while there are handlers.
// The system calls a low-level hook procedure on the thread that installed the hook, and only while that thread
// is retrieving messages. The hook is installed, called back and removed on a dedicated DispatcherQueue thread
// that runs from construction to host stop, so handlers are never delayed by work on the UI thread.
// All state is read and written only on that thread: handler changes are queued to it, so no locks are needed.
internal sealed class GlobalMouseInput : IGlobalMouseInput, IHostedService
{
    public event EventHandler<MouseInputEventArgs>? WheelScrolled
    {
        add => ChangeHandlers(() => _wheelScrolled += value);
        remove => ChangeHandlers(() => _wheelScrolled -= value);
    }

    public event EventHandler<MouseInputEventArgs>? MiddleButtonPressed
    {
        add => ChangeHandlers(() => _middleButtonPressed += value);
        remove => ChangeHandlers(() => _middleButtonPressed -= value);
    }

    public event EventHandler<MouseInputEventArgs>? MiddleButtonReleased
    {
        add => ChangeHandlers(() => _middleButtonReleased += value);
        remove => ChangeHandlers(() => _middleButtonReleased -= value);
    }

    private readonly ILogger<GlobalMouseInput> _logger;
    private readonly HOOKPROC _hookProc;
    // Its dispatcher queue runs the message loop the hook needs
    private readonly DispatcherQueueController _hookThread;

    // Read and written only on the hook thread
    private EventHandler<MouseInputEventArgs>? _wheelScrolled;
    private EventHandler<MouseInputEventArgs>? _middleButtonPressed;
    private EventHandler<MouseInputEventArgs>? _middleButtonReleased;
    private UnhookWindowsHookExSafeHandle? _hook;
    private bool _isStopped;

    public GlobalMouseInput(ILogger<GlobalMouseInput> logger)
    {
        _logger = logger;
        // Kept for the lifetime of this object, so the native callback never outlives its delegate
        _hookProc = MouseProc;
        // Created here rather than in StartAsync, so handlers added before the host starts are not lost
        _hookThread = DispatcherQueueController.CreateOnDedicatedThread();
        _hookThread.DispatcherQueue.TryEnqueue(static () => Thread.CurrentThread.Name = "Global mouse input");
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        // Removes the hook on the thread that installed it, then ends the thread
        TaskCompletionSource stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _hookThread.DispatcherQueue.TryEnqueue(() =>
        {
            StopListening();
            stopped.SetResult();
        });
        await stopped.Task.WaitAsync(cancellationToken);
        await _hookThread.ShutdownQueueAsync().AsTask(cancellationToken);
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

    private void ChangeHandlers(Action change)
    {
        // Changes queued after the host stops are dropped
        _hookThread.DispatcherQueue.TryEnqueue(() =>
        {
            change();
            UpdateHook();
        });
    }

    private void UpdateHook()
    {
        bool hasHandlers = _wheelScrolled is not null || _middleButtonPressed is not null || _middleButtonReleased is not null;

        // A handler change queued after StopListening must not install the hook again
        if (hasHandlers && _hook is null && !_isStopped)
        {
            InstallHook();
        }
        else if (!hasHandlers && _hook is not null)
        {
            UninstallHook();
        }
    }

    private void StopListening()
    {
        _isStopped = true;
        UninstallHook();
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
            // No caller is waiting on the hook thread, so log it; the next handler change tries again
            _logger.LogError(new Win32Exception(error), "Failed to install the mouse hook");
            return;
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
