using System.Diagnostics;

namespace PegasusCursor.Linux;

/// <summary>Le e troca o tema de cursor nos principais desktops Linux.</summary>
internal static class LinuxDesktop
{
    public static bool IsLinux => OperatingSystem.IsLinux();

    public static string DesktopId =>
        $"{Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP")};{Environment.GetEnvironmentVariable("DESKTOP_SESSION")}"
            .ToUpperInvariant();

    private static bool IsGnomeFamily =>
        DesktopId.Contains("GNOME") || DesktopId.Contains("UNITY") ||
        DesktopId.Contains("BUDGIE") || DesktopId.Contains("PANTHEON");

    private static bool IsCinnamon => DesktopId.Contains("CINNAMON");
    private static bool IsMate => DesktopId.Contains("MATE");
    private static bool IsXfce => DesktopId.Contains("XFCE");
    private static bool IsKde => DesktopId.Contains("KDE") || DesktopId.Contains("PLASMA");

    public static string? GetCurrentTheme()
    {
        string? result = null;

        if (IsKde) result = ReadKde();
        else if (IsXfce) result = ReadXfconf();
        else if (IsCinnamon) result = ReadGSettings("org.cinnamon.desktop.interface");
        else if (IsMate) result = ReadGSettings("org.mate.peripherals-mouse");
        else if (IsGnomeFamily) result = ReadGSettings("org.gnome.desktop.interface");

        result ??= ReadEnvironment();
        result ??= ReadGtkSettings("gtk-3.0");
        result ??= ReadGtkSettings("gtk-4.0");

        if (result is null)
        {
            result = ReadGSettings("org.gnome.desktop.interface")
                     ?? ReadGSettings("org.cinnamon.desktop.interface")
                     ?? ReadGSettings("org.mate.peripherals-mouse")
                     ?? ReadKde()
                     ?? ReadXfconf();
        }

        return string.IsNullOrWhiteSpace(result) ? null : result.Trim();
    }

    public static bool SetTheme(string name)
    {
        var attempts = new List<(string File, string[] Arguments)>();

        if (IsKde)
        {
            AddKde(attempts, name);
        }
        else if (IsXfce)
        {
            AddXfce(attempts, name);
        }
        else if (IsCinnamon)
        {
            AddGSettings(attempts, "org.cinnamon.desktop.interface", name);
        }
        else if (IsMate)
        {
            AddGSettings(attempts, "org.mate.peripherals-mouse", name);
        }
        else if (IsGnomeFamily)
        {
            AddGSettings(attempts, "org.gnome.desktop.interface", name);
        }
        else
        {
            AddGSettings(attempts, "org.gnome.desktop.interface", name);
            AddGSettings(attempts, "org.cinnamon.desktop.interface", name);
            AddGSettings(attempts, "org.mate.peripherals-mouse", name);
            AddXfce(attempts, name);
            AddKde(attempts, name);
        }

        foreach (var (file, arguments) in attempts)
        {
            if (HasCommand(file) && Run(file, arguments)) return true;
        }

        return false;
    }

    private static void AddGSettings(List<(string, string[])> attempts, string schema, string name) =>
        attempts.Add(("gsettings", new[] { "set", schema, "cursor-theme", name }));

    private static void AddXfce(List<(string, string[])> attempts, string name)
    {
        attempts.Add(("xfconf-query", new[] { "-c", "xsettings", "-p", "/Gtk/CursorThemeName", "-s", name }));
        attempts.Add(("xfconf-query", new[] { "-c", "xsettings", "-p", "/Gtk/CursorThemeName", "-n", "-t", "string", "-s", name }));
    }

    private static void AddKde(List<(string, string[])> attempts, string name)
    {
        attempts.Add(("plasma-apply-cursortheme", new[] { name }));
        attempts.Add(("kwriteconfig6", new[] { "--file", "kdeglobals", "--group", "Mouse", "--key", "cursorTheme", name }));
        attempts.Add(("kwriteconfig5", new[] { "--file", "kdeglobals", "--group", "Mouse", "--key", "cursorTheme", name }));
    }

    private static string? ReadGSettings(string schema)
    {
        var output = RunCapture("gsettings", "get", schema, "cursor-theme");
        if (output is null) return null;
        return output.Trim().Trim('\'', '"');
    }

    private static string? ReadKde()
    {
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var output = RunCapture("kreadconfig6", "--file", "kdeglobals", "--group", "Mouse", "--key", "cursorTheme");
        if (string.IsNullOrWhiteSpace(output))
        {
            output = RunCapture("kreadconfig5", "--file", "kdeglobals", "--group", "Mouse", "--key", "cursorTheme");
        }

        if (!string.IsNullOrWhiteSpace(output)) return output.Trim();

        // Fallback: le o kdeglobals direto.
        try
        {
            var path = Path.Combine(folder, "kdeglobals");
            if (!File.Exists(path)) return null;

            var inMouse = false;
            foreach (var line in File.ReadLines(path))
            {
                var trimmed = line.Trim();
                if (trimmed.StartsWith('[')) inMouse = trimmed == "[Mouse]";
                else if (inMouse && trimmed.StartsWith("cursorTheme=", StringComparison.Ordinal))
                {
                    return trimmed["cursorTheme=".Length..].Trim();
                }
            }
        }
        catch
        {
            // Sem kdeglobals.
        }

        return null;
    }

    private static string? ReadXfconf()
    {
        var output = RunCapture("xfconf-query", "-c", "xsettings", "-p", "/Gtk/CursorThemeName");
        return string.IsNullOrWhiteSpace(output) ? null : output.Trim();
    }

    private static string? ReadEnvironment()
    {
        var theme = Environment.GetEnvironmentVariable("XCURSOR_THEME");
        return string.IsNullOrWhiteSpace(theme) ? null : theme.Trim();
    }

    private static string? ReadGtkSettings(string folder)
    {
        try
        {
            var path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                folder,
                "settings.ini");

            if (!File.Exists(path)) return null;

            foreach (var line in File.ReadLines(path))
            {
                var trimmed = line.Trim();
                if (trimmed.StartsWith("gtk-cursor-theme-name", StringComparison.Ordinal))
                {
                    var index = trimmed.IndexOf('=');
                    if (index >= 0) return trimmed[(index + 1)..].Trim();
                }
            }
        }
        catch
        {
            // Ignora settings.ini ilegivel.
        }

        return null;
    }

    public static bool HasCommand(string name)
    {
        var path = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(path)) return false;

        foreach (var directory in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                if (File.Exists(Path.Combine(directory, name))) return true;
            }
            catch
            {
                // Caminho invalido no PATH.
            }
        }

        return false;
    }

    public static bool Run(string file, params string[] arguments)
    {
        try
        {
            using var process = StartProcess(file, arguments);
            if (process is null) return false;

            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(6000))
            {
                try { process.Kill(); } catch { }
                return false;
            }

            _ = stdout.GetAwaiter().GetResult();
            _ = stderr.GetAwaiter().GetResult();
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    public static string? RunCapture(string file, params string[] arguments)
    {
        try
        {
            using var process = StartProcess(file, arguments);
            if (process is null) return null;

            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(6000))
            {
                try { process.Kill(); } catch { }
                return null;
            }

            var output = stdout.GetAwaiter().GetResult();
            _ = stderr.GetAwaiter().GetResult();
            return process.ExitCode == 0 ? output : null;
        }
        catch
        {
            return null;
        }
    }

    private static Process? StartProcess(string file, IEnumerable<string> arguments)
    {
        var info = new ProcessStartInfo
        {
            FileName = file,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };

        foreach (var argument in arguments) info.ArgumentList.Add(argument);
        return Process.Start(info);
    }
}
