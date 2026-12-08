using System.Windows.Forms;

namespace Tacita.App;

/// <summary>
/// Marshals callbacks from COM threads onto the UI thread. Audio notifications arrive on
/// arbitrary threads, and every WinForms call has to happen on the thread that owns the tray.
/// </summary>
internal sealed class UiDispatcher : IDisposable
{
    private readonly Control _control = new();

    public UiDispatcher()
    {
        // Force handle creation on the UI thread; BeginInvoke needs a message window.
        _ = _control.Handle;
    }

    public void Post(Action action)
    {
        if (_control.IsDisposed)
        {
            return;
        }

        try
        {
            if (_control.InvokeRequired)
            {
                _control.BeginInvoke(action);
            }
            else
            {
                action();
            }
        }
        catch (InvalidOperationException)
        {
            // The message window is gone: the app is shutting down (ObjectDisposedException is one of these).
        }
    }

    public void Dispose()
    {
        _control.Dispose();
    }
}
