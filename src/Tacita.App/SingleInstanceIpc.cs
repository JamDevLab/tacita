using System.IO.Pipes;

namespace Tacita.App;

/// <summary>
/// Starting Tacita a second time toggles the running instance instead of doing nothing.
/// That makes the exe itself a shortcut for mute.
/// </summary>
internal static class SingleInstanceIpc
{
    private const string PipeName = "Tacita.Instance.v1";

    public static void StartServer(Action toggle)
    {
        _ = Task.Run(async () =>
        {
            while (true)
            {
                try
                {
                    using var server = new NamedPipeServerStream(
                        PipeName,
                        PipeDirection.In,
                        1,
                        PipeTransmissionMode.Byte,
                        PipeOptions.Asynchronous);

                    await server.WaitForConnectionAsync().ConfigureAwait(false);

                    using var reader = new StreamReader(server);
                    var command = await reader.ReadLineAsync().ConfigureAwait(false);
                    if (string.Equals(command?.Trim(), "toggle", StringComparison.OrdinalIgnoreCase))
                    {
                        toggle();
                    }
                }
                catch
                {
                    await Task.Delay(500).ConfigureAwait(false);
                }
            }
        });
    }

    public static bool Send(string command)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
            client.Connect(750);
            using var writer = new StreamWriter(client) { AutoFlush = true };
            writer.WriteLine(command);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
