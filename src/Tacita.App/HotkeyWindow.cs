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
    private bool _registered;
    private bool _disposed;

    public HotkeyWindow()
    {
        CreateHandle(new CreateParams
        {
            Caption = "Tacita.Hotkey",
            Parent = new IntPtr(-3), // HWND_MESSAGE
        });
    }

    public event EventHandler? Pressed;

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
            Pressed?.Invoke(this, EventArgs.Empty);
            return;
        }

        base.WndProc(ref message);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Unregister();

        if (Handle != IntPtr.Zero)
        {
            DestroyHandle();
        }
    }
}
