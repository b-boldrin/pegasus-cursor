using System.Reflection;
namespace PegasusCursor.Linux;

internal static class LinuxAutostart
{
    public static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "autostart",
        "pegasus-cursor.desktop");

    public static bool Exists => File.Exists(FilePath);

    public static void Write()
    {
        try
        {
            var command = BuildCommand();
            if (command is null) return;

            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(
                FilePath,
                $"""
                 [Desktop Entry]
                 Type=Application
                 Name=Pegasus Cursor
                 Comment=Aplica o cursor do Pegasus
                 Exec={command}
                 Terminal=false
                 NoDisplay=false
                 X-GNOME-Autostart-enabled=true
                 """);
        }
        catch
        {
            // Autostart e opcional; falha silenciosa.
        }
    }

    public static void Remove()
    {
        try
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
        }
        catch
        {
            // Sem permissao no diretorio de autostart.
        }
    }

    private static string? BuildCommand()
    {
        var process = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(process)) return null;

        var name = Path.GetFileNameWithoutExtension(process);
        if (name.Equals("dotnet", StringComparison.OrdinalIgnoreCase))
        {
            // Dev (dotnet run): aponta para o assembly publicado no diretorio da app.
            var assembly = Path.Combine(AppContext.BaseDirectory, "PegasusCursor.dll");
            if (!File.Exists(assembly)) return null;
            return $"\"{process}\" \"{assembly}\" --apply";
        }

        return $"\"{process}\" --apply";
    }
}
