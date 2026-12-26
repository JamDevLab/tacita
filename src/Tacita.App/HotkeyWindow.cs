using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Tacita.Core;

namespace Tacita.App;

/// <summary>
/// Message-only window that owns global hotkeys. RegisterHotKey is used instead of a
/// low-level keyboard hook, so games with anti-cheat do not flag the app.
/// </summary>
internal sealed class HotkeyWindow : NativeWindow, IDisposable
{
    private const int BaseHotkeyId = 0x7AC1;

    private readonly System.Windows.Forms.Timer _releaseTimer;
    private readonly Dictionary<int, HotkeyBinding> _bindings = new();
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

    /// <summary>The primary binding that is currently registered, or null.</summary>
    public HotkeyBinding? RegisteredBinding => _bindings.Count > 0 ? _bindings.Values.First() : null;

    /// <summary>All currently registered bindings.</summary>
    public IReadOnlyList<HotkeyBinding> RegisteredBindings => _bindings.Values.ToList();

    /// <summary>
    /// Registers multiple hotkeys. The first one is the primary. If one fails, none is registered,
    /// or with <paramref name="keepWorking"/> all others; the result is false either way.
    /// </summary>
    public bool TryRegister(IReadOnlyList<HotkeyBinding> bindings, out string error, bool keepWorking = false)
    {
        error = string.Empty;
        if (_disposed || bindings == null || bindings.Count == 0)
        {
            error = "No hotkeys provided.";
            return false;
        }

        var held = _releaseTimer.Enabled;
        UnregisterAll();
        if (held)
        {
            // The release of the old key can no longer be seen; without this the microphone would stay open.
            Released?.Invoke(this, EventArgs.Empty);
        }

        for (int i = 0; i < bindings.Count; i++)
        {
            var binding = bindings[i];
            int id = BaseHotkeyId + i;

            if (!Win32.RegisterHotKey(Handle, id, binding.Modifiers | Win32.ModNoRepeat, binding.VirtualKey))
            {
                int err = Marshal.GetLastWin32Error();
                var failure = Loc.F("The hotkey {0} could not be registered (Windows error {1}). Another program may already use it.", binding, err);
                error = error.Length == 0 ? failure : $"{error} {failure}";
                if (keepWorking)
                {
                    continue;
                }

                // Rollback on failure
                UnregisterAll();
                return false;
            }

            _bindings[id] = binding;
        }

        return error.Length == 0;
    }

    public void UnregisterAll()
    {
        _releaseTimer.Stop();

        foreach (var id in _bindings.Keys)
        {
            Win32.UnregisterHotKey(Handle, id);
        }

        _bindings.Clear();
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == Win32.WmHotkey)
        {
            int id = message.WParam.ToInt32();
            if (_bindings.TryGetValue(id, out _))
            {
                if (TrackRelease)
                {
                    _releaseTimer.Stop();
                    _releaseTimer.Start();
                }

                Pressed?.Invoke(this, EventArgs.Empty);
                return;
            }
        }

        base.WndProc(ref message);
    }

    private void OnReleaseTick(object? sender, EventArgs e)
    {
        if (_bindings.Count == 0)
        {
            _releaseTimer.Stop();
            return;
        }

        // Check if any registered binding is still held down
        bool anyDown = false;
        foreach (var binding in _bindings.Values)
        {
            if (IsBindingDown(binding))
            {
                anyDown = true;
                break;
            }
        }

        if (!anyDown)
        {
            _releaseTimer.Stop();
            Released?.Invoke(this, EventArgs.Empty);
        }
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
        UnregisterAll();
        _releaseTimer.Dispose();

        if (Handle != IntPtr.Zero)
        {
            DestroyHandle();
        }
    }
}
