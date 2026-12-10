using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace LastAdded;

/// <summary>Persists the configured storage folders in %LOCALAPPDATA%\LastAdded\settings.json.</summary>
public class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly string _path;

    public SettingsStore(string? storageDirectory = null)
    {
        _path = Path.Combine(storageDirectory ?? MetadataStore.GetDefaultStorageDirectory(), "settings.json");
    }

    public string StoragePath => _path;

    /// <summary>Normalizes a folder path so duplicates compare equal (full path, no trailing separator).</summary>
    public static string NormalizeFolder(string folder)
    {
        var full = Path.GetFullPath(folder);
        var root = Path.GetPathRoot(full);
        return full == root ? full : full.TrimEnd('\\', '/');
    }

    /// <summary>Returns the saved settings; a missing, corrupt or unreadable file yields no folders.</summary>
    public AppSettings Load()
    {
        try
        {
            if (File.Exists(_path))
            {
                var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_path), JsonOptions);
                if (settings?.Folders is not null)
                {
                    settings.Language = Loc.Normalize(settings.Language);
                    settings.Theme = LastAdded.Theme.Normalize(settings.Theme);
                    settings.Folders = settings.Folders
                        .Where(folder => !string.IsNullOrWhiteSpace(folder))
                        .Select(NormalizeFolder)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();
                    return settings;
                }
            }
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            Debug.Print("Settings could not be read: {0}", ex.Message);
        }

        return new AppSettings();
    }

    /// <summary>Writes the settings. Throws <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/> on failure.</summary>
    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, JsonSerializer.Serialize(settings, JsonOptions), System.Text.Encoding.UTF8);
    }
}
