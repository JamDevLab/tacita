using System.Diagnostics;
using System.IO.Pipes;
using Tacita.Core;

namespace Tacita.App;

/// <summary>
/// Starting Tacita again with a command (<c>--toggle</c>, <c>--mute</c>, <c>--unmute</c>,
/// <c>--status</c>) hands it to the running instance over a named pipe and exits at once.
/// CurrentUserOnly keeps other users out: by default everyone may connect for reading, and one such
/// connection would block all commands. The client does not set it, because an elevated script could
/// then no longer reach a normally started Tacita. The name carries the session, like
/// the single-instance mutex, so two people signed in to one PC each reach their own Tacita.
/// </summary>
internal static class SingleInstanceIpc
{
    private static readonly string PipeName = $"Tacita.Instance.v1.{Process.GetCurrentProcess().SessionId}";

    /// <summary>Answers each command with the reply line the caller prints or turns into an exit code.</summary>
    public static void StartServer(Func<RemoteAction, string> handle)
    {
        _ = Task.Run(async () =>
        {
            while (true)
            {
                try
                {
                    using var server = new NamedPipeServerStream(
                        PipeName,
                        PipeDirection.InOut,
                        1,
                        PipeTransmissionMode.Byte,
                        PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);

                    await server.WaitForConnectionAsync().ConfigureAwait(false);

                    using var reader = new StreamReader(server);
                    var command = await reader.ReadLineAsync().ConfigureAwait(false);
                    if (RemoteApi.TryParseAction(command, out var action))
                    {
                        using var writer = new StreamWriter(server) { AutoFlush = true };
                        await writer.WriteLineAsync(handle(action)).ConfigureAwait(false);
                    }
                }
                catch
                {
                    await Task.Delay(500).ConfigureAwait(false);
                }
            }
        });
    }

    /// <summary>Sends a command and returns the reply, or null when no instance answers.</summary>
    public static string? Send(RemoteAction action)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut);
            client.Connect(750);
            // Only the pipe is disposed: disposing the reader first closes it, and disposing the writer
            // then throws, which used to lose the reply.
            var writer = new StreamWriter(client) { AutoFlush = true };
            writer.WriteLine(action.ToString().ToLowerInvariant());
            return new StreamReader(client).ReadLine();
        }
        catch
        {
            return null;
        }
    }
}
