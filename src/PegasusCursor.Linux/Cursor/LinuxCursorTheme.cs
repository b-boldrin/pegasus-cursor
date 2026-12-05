using System.Drawing;
using PegasusCursor.Core;

namespace PegasusCursor.Linux;

/// <summary>
/// Instala o tema Xcursor em ~/.local/share/icons e troca o tema ativo.
/// Alterna entre dois nomes (PegasusCursor-1/2) porque trocar o conteudo de um
/// tema ja carregado nem sempre forca o desktop a recarregar o cursor.
/// </summary>
internal sealed class LinuxCursorTheme
{
    public sealed record Outcome(bool Installed, bool Applied, string ThemeName, string Message);

    public LinuxCursorTheme(AppConfig config)
    {
        _ = config;
    }

    public static string DataHome
    {
        get
        {
            var xdg = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
            if (!string.IsNullOrWhiteSpace(xdg)) return xdg;
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share");
        }
    }

    public static string IconsDirectory => Path.Combine(DataHome, "icons");

    public static string StatePath => Path.Combine(ConfigStore.Directory, "linux-state.json");

    public Outcome Apply(Color color)
    {
        if (!LinuxDesktop.IsLinux)
        {
            return new Outcome(false, false, string.Empty, "A troca de tema so funciona no Linux.");
        }

        var state = ConfigStore.LoadAux<LinuxState>(StatePath) ?? new LinuxState();
        var current = LinuxDesktop.GetCurrentTheme();

        var previous = state.AppliedByUs && !string.IsNullOrWhiteSpace(state.PreviousTheme)
            ? state.PreviousTheme!
            : current ?? "Adwaita";

        if (IsOurs(previous))
        {
            previous = ReadInherits(previous) ?? state.PreviousTheme ?? "Adwaita";
        }

        previous = ThemeWriter.SanitizeInherits(previous);

        var slot = state.Slot == 1 ? 2 : 1;
        var name = ThemeName(slot);
        var directory = Path.Combine(IconsDirectory, name);

        var art = PegasusImage.LoadArt();
        ThemeWriter.Write(directory, art, color, previous);
        ThemeWriter.CopyToLegacyPath(directory);

        var applied = LinuxDesktop.SetTheme(name);

        state.PreviousTheme = previous;
        state.Slot = slot;
        if (applied)
        {
            state.AppliedByUs = true;
            state.CurrentTheme = name;
        }

        ConfigStore.SaveAux(StatePath, state);

        return applied
            ? new Outcome(true, true, name, $"Tema {name} aplicado.")
            : new Outcome(
                true,
                false,
                name,
                $"O tema {name} foi instalado, mas o desktop nao confirmou a troca. " +
                $"Selecione \"{name}\" nas configuracoes de cursor do sistema.");
    }

    public bool Restore()
    {
        if (!LinuxDesktop.IsLinux) return false;

        var state = ConfigStore.LoadAux<LinuxState>(StatePath);
        if (state is null || !state.AppliedByUs) return false;

        var current = LinuxDesktop.GetCurrentTheme();
        if (current is not null && !IsOurs(current))
        {
            // O usuario mudou o tema por conta propria; nao sobrescreve.
            state.AppliedByUs = false;
            state.CurrentTheme = null;
            ConfigStore.SaveAux(StatePath, state);
            return true;
        }

        var previous = ThemeWriter.SanitizeInherits(state.PreviousTheme);
        var restored = LinuxDesktop.SetTheme(previous);

        state.AppliedByUs = false;
        state.CurrentTheme = null;
        ConfigStore.SaveAux(StatePath, state);
        return restored;
    }

    public static string ThemeName(int slot) => $"PegasusCursor-{slot}";

    public static bool IsOurs(string? name) =>
        name?.StartsWith("PegasusCursor", StringComparison.Ordinal) == true;

    private static string? ReadInherits(string themeName)
    {
        try
        {
            var index = Path.Combine(IconsDirectory, themeName, "index.theme");
            if (!File.Exists(index)) return null;

            foreach (var line in File.ReadLines(index))
            {
                var trimmed = line.Trim();
                if (trimmed.StartsWith("Inherits=", StringComparison.Ordinal))
                {
                    return trimmed["Inherits=".Length..].Trim();
                }
            }
        }
        catch
        {
            // Tema sem index.theme.
        }

        return null;
    }
}
