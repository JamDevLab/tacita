using System.Security.Cryptography;
using System.Text;

namespace Tacita.Core;

/// <summary>What a remote caller (command line, HTTP) asks Tacita to do.</summary>
public enum RemoteAction
{
    Toggle,
    Mute,
    Unmute,
    Status,
}

/// <summary>Result of <see cref="RemoteApi.Handle"/>: an HTTP answer and the action to run, if any.</summary>
public sealed record RemoteResponse(int StatusCode, string Body, RemoteAction? Action)
{
    /// <summary>The complete HTTP/1.1 response including headers.</summary>
    public string ToHttp()
    {
        var reason = StatusCode switch
        {
            200 => "OK",
            400 => "Bad Request",
            401 => "Unauthorized",
            403 => "Forbidden",
            404 => "Not Found",
            405 => "Method Not Allowed",
            429 => "Too Many Requests",
            _ => "Error",
        };
        var length = Encoding.UTF8.GetByteCount(Body);
        return $"HTTP/1.1 {StatusCode} {reason}\r\nContent-Type: application/json\r\nContent-Length: {length}\r\nConnection: close\r\nCache-Control: no-store\r\n\r\n{Body}";
    }
}

/// <summary>
/// Decides what an HTTP request to Tacita's optional remote control may do. Pure logic with no
/// sockets, so every security rule is covered by unit tests.
/// </summary>
public sealed class RemoteApi
{
    /// <summary>Requests larger than this are dropped by the server before they reach <see cref="Handle"/>.</summary>
    public const int MaxRequestHeadBytes = 8192;

    private const int MaxFailures = 5;
    private static readonly TimeSpan LockoutWindow = TimeSpan.FromMinutes(1);

    private readonly byte[] _token;
    private readonly bool _allowUnmute;
    private readonly Func<DateTime> _now;
    private readonly object _gate = new();
    private readonly Queue<DateTime> _failures = new();

    public RemoteApi(string token, bool allowUnmute, Func<DateTime>? now = null)
    {
        if (string.IsNullOrEmpty(token))
        {
            throw new ArgumentException("A token is required.", nameof(token));
        }

        _token = Encoding.UTF8.GetBytes(token);
        _allowUnmute = allowUnmute;
        _now = now ?? (() => DateTime.UtcNow);
    }

    /// <summary>A random token with 128 bits of entropy, as 32 hex characters.</summary>
    public static string NewToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();

    /// <summary>Parses <c>toggle</c>, <c>mute</c>, <c>unmute</c> or <c>status</c>, with or without a leading <c>--</c> or <c>/</c>.</summary>
    public static bool TryParseAction(string? text, out RemoteAction action)
    {
        action = default;
        var name = text?.Trim().TrimStart('-', '/').ToLowerInvariant();
        switch (name)
        {
            case "toggle": action = RemoteAction.Toggle; return true;
            case "mute": action = RemoteAction.Mute; return true;
            case "unmute": action = RemoteAction.Unmute; return true;
            case "status": action = RemoteAction.Status; return true;
            default: return false;
        }
    }

    /// <summary>The state as JSON for HTTP clients, for example <c>{"muted":true}</c>; <c>null</c> when unknown.</summary>
    public static string StateJson(MicState state) => state switch
    {
        MicState.Muted => "{\"muted\":true}",
        MicState.Unmuted => "{\"muted\":false}",
        _ => "{\"muted\":null}",
    };

    /// <summary>
    /// Handles one request head (request line and headers). <paramref name="state"/> is the current
    /// device state. For actions the body already shows the state the command leads to.
    /// </summary>
    public RemoteResponse Handle(string requestHead, MicState state)
    {
        if (IsLockedOut())
        {
            return Error(429, "too many failed attempts");
        }

        var lines = requestHead.Split("\r\n", StringSplitOptions.None);
        var requestLine = lines[0].Split(' ');
        if (requestLine.Length != 3 || !requestLine[2].StartsWith("HTTP/1.", StringComparison.Ordinal))
        {
            return Error(400, "malformed request");
        }

        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in lines.Skip(1))
        {
            if (line.Length == 0)
            {
                break;
            }

            var colon = line.IndexOf(':');
            if (colon <= 0)
            {
                return Error(400, "malformed request");
            }

            headers[line[..colon].Trim()] = line[(colon + 1)..].Trim();
        }

        // Browsers always send Origin on cross-site requests. A real client (ESP32, Home
        // Assistant, curl) does not, so refusing it shuts out web pages that try to reach the
        // endpoint, on top of the token.
        if (headers.ContainsKey("Origin"))
        {
            return Error(403, "browser requests are not accepted");
        }

        var given = GivenToken(headers);
        if (given is null)
        {
            // Not a guess, so it does not count: web pages can send such requests without an Origin header.
            return Error(401, "invalid token");
        }

        if (!TokenMatches(given))
        {
            RecordFailure();
            return Error(401, "invalid token");
        }

        var path = requestLine[1];
        var query = path.IndexOf('?');
        if (query >= 0)
        {
            path = path[..query];
        }

        var method = requestLine[0];
        switch (path.ToLowerInvariant())
        {
            case "/state":
                return method == "GET"
                    ? new RemoteResponse(200, StateJson(state), RemoteAction.Status)
                    : Error(405, "use GET");
            case "/mute":
            case "/unmute":
            case "/toggle":
                if (method != "POST")
                {
                    return Error(405, "use POST");
                }

                TryParseAction(path, out var action);
                return Command(action, state);
            default:
                return Error(404, "not found");
        }
    }

    private RemoteResponse Command(RemoteAction action, MicState state)
    {
        // Unmuting from outside means anyone who gets hold of the token can open the microphone,
        // so it is a separate opt-in. A toggle only counts as safe when it would mute.
        var wouldUnmute = action == RemoteAction.Unmute || (action == RemoteAction.Toggle && state != MicState.Unmuted);
        if (wouldUnmute && !_allowUnmute)
        {
            return Error(403, "remote unmute is disabled");
        }

        // A toggle is settled here: run later, it could open the microphone if the state changed meanwhile.
        var mute = action == RemoteAction.Mute || (action == RemoteAction.Toggle && !wouldUnmute);
        return new RemoteResponse(
            200,
            StateJson(mute ? MicState.Muted : MicState.Unmuted),
            mute ? RemoteAction.Mute : RemoteAction.Unmute);
    }

    private static string? GivenToken(Dictionary<string, string> headers)
    {
        if (headers.TryGetValue("Authorization", out var auth) && auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return auth[7..].Trim();
        }

        return headers.TryGetValue("X-Tacita-Token", out var custom) ? custom : null;
    }

    private bool TokenMatches(string given)
    {
        // FixedTimeEquals: the comparison time must not reveal how many leading characters matched.
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(given), _token);
    }

    private bool IsLockedOut()
    {
        lock (_gate)
        {
            var cutoff = _now() - LockoutWindow;
            while (_failures.Count > 0 && _failures.Peek() < cutoff)
            {
                _failures.Dequeue();
            }

            return _failures.Count >= MaxFailures;
        }
    }

    private void RecordFailure()
    {
        lock (_gate)
        {
            _failures.Enqueue(_now());
        }
    }

    private static RemoteResponse Error(int status, string message) =>
        new(status, "{\"error\":\"" + message + "\"}", null);
}
