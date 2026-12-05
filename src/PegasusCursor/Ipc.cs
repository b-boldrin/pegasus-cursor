using System.IO.Pipes;
using System.Text;

namespace PegasusCursor;

/// <summary>
/// Canal simples entre instancias: a segunda instancia avisa a primeira para abrir
/// as configuracoes (ou sair) em vez de subir outro Pegasus.
/// </summary>
internal static class Ipc
{
    private const string PipeName = "PegasusCursor.Ipc";
    private static readonly Encoding Utf8 = new UTF8Encoding(false);

    public static void StartServer(Action<string> onCommand)
    {
        var thread = new Thread(() => ServerLoop(onCommand))
        {
            IsBackground = true,
            Name = "PegasusCursor.Ipc",
        };
        thread.Start();
    }

    private static void ServerLoop(Action<string> onCommand)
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

                server.WaitForConnection();
                using var reader = new StreamReader(server, Utf8);
                var command = reader.ReadLine();
                if (!string.IsNullOrWhiteSpace(command)) onCommand(command.Trim());
            }
            catch
            {
                Thread.Sleep(250);
            }
        }
    }

    public static bool Send(string command, int timeoutMs = 1500)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
            client.Connect(timeoutMs);
            using var writer = new StreamWriter(client, Utf8) { AutoFlush = true };
            writer.WriteLine(command);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
