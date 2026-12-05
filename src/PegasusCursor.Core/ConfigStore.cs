using System.Text.Json;

namespace PegasusCursor.Core;

public static class ConfigStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
    };

    /// <summary>%APPDATA%\PegasusCursor no Windows, ~/.config/PegasusCursor no Linux.</summary>
    public static string Directory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PegasusCursor");

    public static string FilePath => Path.Combine(Directory, "config.json");

    public static AppConfig Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var config = JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(FilePath), Options);
                if (config is not null)
                {
                    config.Normalize();
                    return config;
                }
            }
        }
        catch
        {
            // Configuracao corrompida nao pode impedir o app de abrir.
        }

        var fallback = new AppConfig();
        fallback.Normalize();
        return fallback;
    }

    public static void Save(AppConfig config)
    {
        try
        {
            config.Normalize();
            System.IO.Directory.CreateDirectory(Directory);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(config, Options));
        }
        catch
        {
            // Sem permissao de escrita: o app continua com a configuracao em memoria.
        }
    }

    /// <summary>JSON no mesmo formato do config.json, para arquivos auxiliares.</summary>
    public static T? LoadAux<T>(string path) where T : class
    {
        try
        {
            return File.Exists(path)
                ? JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options)
                : null;
        }
        catch
        {
            return null;
        }
    }

    public static void SaveAux<T>(string path, T value)
    {
        try
        {
            System.IO.Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(value, Options));
        }
        catch
        {
            // Estado auxiliar e opcional.
        }
    }
}
