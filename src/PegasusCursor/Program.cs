using System.Threading;
using PegasusCursor.Core;

namespace PegasusCursor;

internal static class Program
{
    private const string MutexName = @"Local\PegasusCursor.SingleInstance";

    [STAThread]
    private static int Main(string[] args)
    {
        if (SelfTest.TryRun(args, out var exitCode)) return exitCode;

        try
        {
            if (args.Any(arg => arg.Equals("--ui-preview", StringComparison.OrdinalIgnoreCase)))
            {
                return PreviewUi();
            }

            return Run(args);
        }
        catch (Exception ex)
        {
            try
            {
                File.WriteAllText(
                    Path.Combine(Path.GetTempPath(), "pegasus-error.txt"),
                    ex.ToString());
            }
            catch
            {
                // Se nem o log puder ser escrito, nao ha mais o que fazer.
            }

            return 1;
        }
    }

    private static int Run(string[] args)
    {        using var mutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
        if (!createdNew)
        {
            // Ja existe um Pegasus rodando: pede para ele abrir as configuracoes
            // (ou sair, quando chamado com --quit).
            var quit = args.Any(arg => arg.Equals("--quit", StringComparison.OrdinalIgnoreCase));
            Ipc.Send(quit ? "quit" : "show");
            return 0;
        }

        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => LogCrash(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => LogCrash(e.ExceptionObject as Exception);

        using var app = new TrayApp();

        Ipc.StartServer(command =>
        {
            if (command == "quit") app.Quit();
            else app.ShowConfig();
        });

        Application.Run(app);
        return 0;
    }

    /// <summary>
    /// Abre so a janela de configuracao, sem bandeja e sem trocar o cursor.
    /// Usado para gerar as imagens de documentacao.
    /// </summary>
    private static int PreviewUi()
    {
        ApplicationConfiguration.Initialize();

        var config = new AppConfig();
        config.Normalize();

        using var art = PegasusArt.Load();
        using var handArt = PegasusArt.LoadHand();
        using var engine = new CursorEngine(art, handArt);
        engine.SetPreviewColor(
            config.Rainbow
                ? AppConfig.FromHsl(285)
                : AppConfig.ParseColor(config.Color));

        using var form = new MainForm(config, engine, art, handArt) { PreviewMode = true };
        Application.Run(form);
        return 0;
    }

    private static void LogCrash(Exception? exception)
    {
        try
        {
            File.AppendAllText(
                Path.Combine(Path.GetTempPath(), "pegasus-error.txt"),
                $"[{DateTime.Now:O}] {exception}{Environment.NewLine}");
        }
        catch
        {
            // Sem log, mas sem derrubar de novo.
        }
    }
}
