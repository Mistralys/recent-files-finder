using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace LastAdded;

public class MetadataStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private const string LegacyFileName = ".lastAdded.meta.json";

    private readonly string _jsonPath;
    private readonly string _legacyJsonPath;
    private MetadataRoot _data;

    /// <param name="basePath">Library root; keys are relative to it.</param>
    /// <param name="storageDirectory">Where the metadata file lives. Defaults to %LOCALAPPDATA%\LastAdded.</param>
    public MetadataStore(string basePath, string? storageDirectory = null)
    {
        BasePath = basePath;
        _legacyJsonPath = Path.Combine(basePath, LegacyFileName);
        _jsonPath = Path.Combine(storageDirectory ?? GetDefaultStorageDirectory(), GetFileName(basePath));
        _data = Load();
    }

    /// <summary>Raised when the metadata file could not be written.</summary>
    public event Action<Exception>? SaveFailed;

    public string BasePath { get; }

    /// <summary>Full path of the metadata file in use.</summary>
    public string StoragePath => _jsonPath;

    public static string GetDefaultStorageDirectory() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LastAdded");

    // One file per library root, so different Series folders do not share counters.
    private static string GetFileName(string basePath)
    {
        var normalized = Path.GetFullPath(basePath).TrimEnd('\\', '/').ToUpperInvariant();
        var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(normalized));
        return $"meta-{Convert.ToHexString(hash, 0, 8)}.json";
    }

    public int GetViewCount(string relativePath) =>
        _data.Files.TryGetValue(relativePath, out var meta) ? meta.ViewCount : 0;

    public DateTime? GetLastWatched(string relativePath) =>
        _data.Files.TryGetValue(relativePath, out var meta) ? meta.LastWatched : null;

    public void RecordView(string relativePath) => RecordViews([relativePath]);

    /// <summary>Adds one view to every given file in a single read-modify-write cycle.</summary>
    public void RecordViews(IEnumerable<string> relativePaths)
    {
        _data = Load();
        var now = DateTime.Now;

        foreach (var relativePath in relativePaths.Distinct())
        {
            if (!_data.Files.TryGetValue(relativePath, out var meta))
            {
                meta = new FileMetadata();
                _data.Files[relativePath] = meta;
            }

            meta.ViewCount++;
            meta.LastWatched = now;
        }

        Save();
    }

    /// <summary>Removes the view data of every given file in a single read-modify-write cycle.</summary>
    public void ResetViews(IEnumerable<string> relativePaths)
    {
        _data = Load();

        foreach (var relativePath in relativePaths)
        {
            _data.Files.Remove(relativePath);
        }

        Save();
    }

    /// <summary>Writes all metadata to <paramref name="exportPath"/>. Throws on I/O failure.</summary>
    public void Export(string exportPath)
    {
        _data = Load();
        WriteJson(exportPath, _data);
    }

    /// <summary>
    /// Merges the metadata in <paramref name="importPath"/> into the store: entries present in the
    /// file overwrite existing ones, other entries are kept. Returns the number of entries imported.
    /// Throws if the file is unreadable or not valid metadata; the store is left untouched in that case.
    /// </summary>
    public int Import(string importPath)
    {
        var json = File.ReadAllText(importPath);
        var imported = JsonSerializer.Deserialize<MetadataRoot>(json, JsonOptions);
        if (imported?.Files is null)
        {
            throw new JsonException("The file does not contain metadata.");
        }

        _data = Load();

        foreach (var (relativePath, meta) in imported.Files)
        {
            if (meta is null)
            {
                continue;
            }

            _data.Files[relativePath] = meta;
        }

        Save();
        return imported.Files.Count;
    }

    private MetadataRoot Load()
    {
        // Prefer the local file; fall back to a pre-1.2 file next to the media (migration).
        foreach (var path in new[] { _jsonPath, _legacyJsonPath })
        {
            try
            {
                if (File.Exists(path))
                {
                    var json = File.ReadAllText(path);
                    return JsonSerializer.Deserialize<MetadataRoot>(json, JsonOptions) ?? new MetadataRoot();
                }
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                // Corrupt or unreadable — reset to empty metadata. Unexpected exceptions propagate instead of being masked.
                Debug.Print("Metadata could not be read from {0}: {1}", path, ex.Message);
                return new MetadataRoot();
            }
        }

        return new MetadataRoot();
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_jsonPath)!);
            WriteJson(_jsonPath, _data);
        }
        catch (Exception ex)
        {
            // Persistence is skipped, but the application keeps running; the UI decides how to tell the user.
            SaveFailed?.Invoke(ex);
        }
    }

    private static void WriteJson(string path, MetadataRoot data)
    {
        var json = JsonSerializer.Serialize(data, JsonOptions);
        using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        using var writer = new StreamWriter(stream, System.Text.Encoding.UTF8);
        writer.Write(json);
    }
}
