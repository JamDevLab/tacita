using System.Windows.Forms;
using Tacita.Core;

namespace Tacita.App;

/// <summary>
/// Message-only window that owns the global hotkey. RegisterHotKey is used instead of a
/// low-level keyboard hook, so games with anti-cheat do not flag the app.
/// </summary>
internal sealed class HotkeyWindow : NativeWindow, IDisposable
{
    private const int HotkeyId = 0x7AC1;

    private readonly System.Windows.Forms.Timer _releaseTimer;
    private bool _registered;
    private bool _disposed;

    public HotkeyWindow()
    {
        CreateHandle(new CreateParams
        {
            Caption = "Tacita.Hotkey",
            Parent = new IntPtr(-3), // HWND_MESSAGE
        });

        // RegisterHotKey only reports the key press. Polling one known key is cheaper than
        // a keyboard hook and tells us when a push-to-talk key is released.
        _releaseTimer = new System.Windows.Forms.Timer { Interval = 25 };
        _releaseTimer.Tick += OnReleaseTick;
    }

    public event EventHandler? Pressed;

    /// <summary>Raised once the bound key and its modifiers are no longer held.</summary>
    public event EventHandler? Released;

    /// <summary>
    /// Enables release tracking. Only needed in push-to-talk mode; in toggle mode the
    /// hotkey is a one-shot event and no timer is started.
    /// </summary>
    public bool TrackRelease { get; set; }

    /// <summary>The binding that is currently registered, or null.</summary>
    public HotkeyBinding? RegisteredBinding { get; private set; }

    public bool TryRegister(HotkeyBinding binding)
    {
        if (_disposed)
        {
            return false;
        }

        Unregister();

        if (!Win32.RegisterHotKey(Handle, HotkeyId, binding.Modifiers | Win32.ModNoRepeat, binding.VirtualKey))
        {
            return false;
        }

        _registered = true;
        RegisteredBinding = binding;
        return true;
    }

    public void Unregister()
    {
        _releaseTimer.Stop();

        if (!_registered)
        {
            return;
        }

        Win32.UnregisterHotKey(Handle, HotkeyId);
        _registered = false;
        RegisteredBinding = null;
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == Win32.WmHotkey && message.WParam.ToInt32() == HotkeyId)
        {
            if (TrackRelease)
            {
                _releaseTimer.Stop();
                _releaseTimer.Start();
            }

            Pressed?.Invoke(this, EventArgs.Empty);
            return;
        }

        base.WndProc(ref message);
    }

    private void OnReleaseTick(object? sender, EventArgs e)
    {
        if (RegisteredBinding is not { } binding)
        {
            _releaseTimer.Stop();
            return;
        }

        if (IsBindingDown(binding))
        {
            return;
        }

        _releaseTimer.Stop();
        Released?.Invoke(this, EventArgs.Empty);
    }

    private static bool IsBindingDown(HotkeyBinding binding)
    {
        if (!Win32.IsKeyDown((int)binding.VirtualKey))
        {
            return false;
        }

        if ((binding.Modifiers & HotkeyBinding.ModCtrl) != 0 && !Win32.IsKeyDown(0x11)) // VK_CONTROL
        {
            return false;
        }

        if ((binding.Modifiers & HotkeyBinding.ModAlt) != 0 && !Win32.IsKeyDown(0x12)) // VK_MENU
        {
            return false;
        }

        if ((binding.Modifiers & HotkeyBinding.ModShift) != 0 && !Win32.IsKeyDown(0x10)) // VK_SHIFT
        {
            return false;
        }

        if ((binding.Modifiers & HotkeyBinding.ModWin) != 0 &&
            !Win32.IsKeyDown(0x5B) /* VK_LWIN */ &&
            !Win32.IsKeyDown(0x5C) /* VK_RWIN */)
        {
            return false;
        }

        return true;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Unregister();
        _releaseTimer.Dispose();

        if (Handle != IntPtr.Zero)
        {
            DestroyHandle();
        }
    }
}
