using System.Net;
using System.Net.Sockets;
using System.Text;
using Tacita.Core;

namespace Tacita.App;

/// <summary>
/// Optional HTTP endpoint for ESP32, Home Assistant and scripts. A plain <see cref="TcpListener"/>
/// instead of HttpListener: binding to the LAN with HttpListener needs administrator rights or a
/// URL reservation, a listener on a plain socket does not. All decisions live in <see cref="RemoteApi"/>.
/// </summary>
internal sealed class RemoteServer : IDisposable
{
    private const int MaxConnections = 8;
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(3);

    private readonly TcpListener _listener;
    private readonly RemoteApi _api;
    private readonly Func<MicState> _getState;
    private readonly Action<RemoteAction> _run;
    private readonly ITacitaLog _log;
    private readonly SemaphoreSlim _slots = new(MaxConnections);
    private readonly CancellationTokenSource _stop = new();

    public RemoteServer(RemoteSettings settings, Func<MicState> getState, Action<RemoteAction> run, ITacitaLog log)
    {
        _api = new RemoteApi(settings.Token, settings.AllowUnmute);
        _getState = getState;
        _run = run;
        _log = log;
        _listener = new TcpListener(settings.AllowLan ? IPAddress.Any : IPAddress.Loopback, settings.Port);
        Description = $"{(settings.AllowLan ? "all network interfaces" : "this PC only")}, port {settings.Port}";
    }

    public string Description { get; }

    /// <summary>Starts listening; throws a <see cref="SocketException"/> when the port is taken.</summary>
    public void Start()
    {
        _listener.Start();
        _ = Task.Run(AcceptLoop);
    }

    private async Task AcceptLoop()
    {
        while (!_stop.IsCancellationRequested)
        {
            try
            {
                var client = await _listener.AcceptTcpClientAsync(_stop.Token).ConfigureAwait(false);
                if (!_slots.Wait(0))
                {
                    client.Dispose();
                    continue;
                }

                _ = Task.Run(() => Serve(client));
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception ex) when (ex is SocketException or ObjectDisposedException)
            {
                if (_stop.IsCancellationRequested)
                {
                    return;
                }

                await Task.Delay(500).ConfigureAwait(false);
            }
        }
    }

    private async Task Serve(TcpClient client)
    {
        try
        {
            using (client)
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
                timeout.CancelAfter(ReadTimeout);

                var stream = client.GetStream();
                var head = await ReadHead(stream, timeout.Token).ConfigureAwait(false);
                var state = _getState();
                var response = head is null
                    ? new RemoteResponse(400, "{\"error\":\"malformed request\"}", null)
                    : _api.Handle(head, state);

                var who = (client.Client.RemoteEndPoint as IPEndPoint)?.Address;
                if (response.Action is RemoteAction action && action != RemoteAction.Status)
                {
                    _log.Info($"Remote {action.ToString().ToLowerInvariant()} from {who}.");
                    _run(action);
                }
                else if (response.StatusCode is 401 or 403 or 429)
                {
                    _log.Warn($"Remote request from {who} refused ({response.StatusCode}).");
                }

                var bytes = Encoding.UTF8.GetBytes(response.ToHttp());
                await stream.WriteAsync(bytes, timeout.Token).ConfigureAwait(false);
            }
        }
        catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException)
        {
            // A client that disconnects or stalls is dropped without an answer.
        }
        finally
        {
            _slots.Release();
        }
    }

    /// <summary>Reads up to the blank line that ends the headers; null when it is too long or cut off.</summary>
    private static async Task<string?> ReadHead(NetworkStream stream, CancellationToken token)
    {
        var buffer = new byte[RemoteApi.MaxRequestHeadBytes];
        var length = 0;
        while (length < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(length), token).ConfigureAwait(false);
            if (read == 0)
            {
                return null;
            }

            length += read;
            var text = Encoding.ASCII.GetString(buffer, 0, length);
            var end = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
            if (end >= 0)
            {
                return text[..(end + 4)];
            }
        }

        return null;
    }

    public void Dispose()
    {
        _stop.Cancel();
        _listener.Stop();
        _stop.Dispose();
    }
}
