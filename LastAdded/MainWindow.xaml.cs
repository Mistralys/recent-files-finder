using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace LastAdded;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    // Only files with these extensions are listed (case-insensitive, leading dot included).
    private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mkv", ".mp4", ".m4v", ".avi", ".mov", ".webm", ".wmv", ".flv", ".mpg", ".mpeg",
        ".ts", ".m2ts", ".mts", ".ogv", ".3gp", ".divx", ".vob"
    };

    private ICollectionView ItemList = null!;
    private readonly MetadataStore _metadataStore;
    private readonly ObservableCollection<FileEntry> _fileEntries;
    private bool _saveFailureReported;

    public MainWindow()
    {
        InitializeComponent();

        var version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
        if (version != null)
        {
            Title += $" v{version.ToString(3)}";
        }

        var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Series");

        if (!Directory.Exists(path))
        {
            // Silent fallback: the binary is typically placed above the Series folder, or inside it.
            path = AppDomain.CurrentDomain.BaseDirectory;
        }

        var files = GetAllFiles(path);
        Debug.Print("Path: {0}", path);

        _metadataStore = new MetadataStore(path);
        _metadataStore.SaveFailed += OnMetadataSaveFailed;
        var metadataStore = _metadataStore;
        var fileEntries = new ObservableCollection<FileEntry>();
        _fileEntries = fileEntries;

        var limit = 1000;
        var count = 0;
        var series = new SortedDictionary<string, SeriesEntry>();

        foreach (var file in files)
        {
            if (count >= limit)
            {
                break;
            }

            var entry = new FileEntry(file, metadataStore);
            fileEntries.Add(entry);

            if (!series.ContainsKey(entry.SeriesName))
            {
                series.Add(entry.SeriesName, new SeriesEntry(entry.SeriesName));
            }

            series[entry.SeriesName].RegisterEntry(entry);
            count++;
        }

        var filterableCollection = new CollectionViewSource { Source = fileEntries };
        ItemList = filterableCollection.View;

        ItemList.Filter = item => !HasFilter ||
            (SeriesList.SelectedItem is SeriesEntry selectedSeries &&
             ((FileEntry)item).SeriesName == selectedSeries.Name);

        FilesList.ItemsSource = ItemList;
        SeriesList.ItemsSource = series.Values.ToList();
    }

    public bool HasFilter => SeriesList.SelectedItem != null;

    private List<string> GetAllFiles(string directory)
    {
        if (!Directory.Exists(directory))
        {
            return [];
        }

        var files = Directory.GetFiles(directory, "*.*", SearchOption.AllDirectories)
            .Where(file => VideoExtensions.Contains(Path.GetExtension(file)))
            .ToList();
        files.Sort((a, b) => File.GetCreationTime(a).CompareTo(File.GetCreationTime(b)) * -1);
        return files;
    }

    private void FilesList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (FilesList.SelectedItem is not FileEntry entry)
        {
            return;
        }

        entry.Open();
    }

    private void SeriesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ItemList.Refresh();
    }

    private void BtnRemoveFilter_Click(object sender, RoutedEventArgs e)
    {
        SeriesList.SelectedItem = null;
    }

    private void FilesList_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        var row = ItemsControl.ContainerFromElement(FilesList, e.OriginalSource as DependencyObject) as DataGridRow;
        if (row == null || row.IsSelected)
        {
            // Right-clicking inside an existing selection keeps it, so the menu acts on all selected rows.
            return;
        }

        FilesList.SelectedItems.Clear();
        row.IsSelected = true;
    }

    private void FilesList_IncreaseViews_Click(object sender, RoutedEventArgs e)
    {
        var selected = FilesList.SelectedItems.OfType<FileEntry>().ToList();
        if (selected.Count == 0)
        {
            return;
        }

        _metadataStore.RecordViews(selected.Select(entry => entry.RelativePath));

        foreach (var entry in selected)
        {
            entry.RefreshMetadata();
        }
    }

    private void FilesList_ResetViews_Click(object sender, RoutedEventArgs e)
    {
        var selected = FilesList.SelectedItems.OfType<FileEntry>().ToList();
        if (selected.Count == 0)
        {
            return;
        }

        _metadataStore.ResetViews(selected.Select(entry => entry.RelativePath));

        foreach (var entry in selected)
        {
            entry.RefreshMetadata();
        }
    }

    private void OnMetadataSaveFailed(Exception ex)
    {
        // Report once per session; repeating the dialog on every view would be noise.
        if (_saveFailureReported)
        {
            return;
        }

        _saveFailureReported = true;
        Dispatcher.Invoke(() => MessageBox.Show(
            $"Impossible d'enregistrer le compteur de vues :\n{_metadataStore.StoragePath}\n\n{ex.Message}",
            "Compteur non enregistré",
            MessageBoxButton.OK,
            MessageBoxImage.Warning));
    }

    private void BtnExport_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Exporter les vues",
            Filter = "Fichier JSON (*.json)|*.json",
            FileName = $"lastAdded-vues-{DateTime.Now:yyyy-MM-dd}.json",
            DefaultExt = ".json"
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            _metadataStore.Export(dialog.FileName);
            MessageBox.Show(
                $"Vues exportées :\n{dialog.FileName}",
                "Export terminé",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Échec de l'export :\n{ex.Message}",
                "Export impossible",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void BtnImport_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Importer les vues",
            Filter = "Fichier JSON (*.json)|*.json|Tous les fichiers (*.*)|*.*",
            CheckFileExists = true
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            var count = _metadataStore.Import(dialog.FileName);

            foreach (var entry in _fileEntries)
            {
                entry.RefreshMetadata();
            }

            MessageBox.Show(
                count == 0
                    ? "Le fichier ne contient aucune vue."
                    : $"Vues importées : {count}\n\nLes entrées existantes du même fichier ont été remplacées.",
                "Import terminé",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(
                $"Échec de l'import (fichier invalide ou illisible) :\n{ex.Message}",
                "Import impossible",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}

public class SeriesEntry
{
    private readonly List<FileEntry> _entries = [];

    public SeriesEntry(string name)
    {
        Name = name;
    }

    public string Name { get; }

    public void RegisterEntry(FileEntry entry)
    {
        _entries.Add(entry);
    }

    public IReadOnlyList<FileEntry> Entries => _entries;
}

public partial class FileEntry : INotifyPropertyChanged
{
    private readonly string _file;
    private string _seriesName = "UNKNOWN";
    private int _season;
    private int _episode;
    private readonly MetadataStore _metadataStore;

    public event PropertyChangedEventHandler? PropertyChanged;

    public FileEntry(string file, MetadataStore metadataStore)
    {
        _file = file;
        _metadataStore = metadataStore;
        Parse();
    }

    public string FileName => Path.GetFileName(_file);
    public string SeriesName => _seriesName;
    public string Episode => string.Format("S{0:D2}E{1:D2}", _season, _episode);
    public DateTime CreationTime => File.GetCreationTime(_file);
    public string FullPath => _file;
    public string RelativePath => Path.GetRelativePath(_metadataStore.BasePath, _file).Replace('\\', '/');
    public int ViewCount => _metadataStore.GetViewCount(RelativePath);
    public DateTime? LastWatched => _metadataStore.GetLastWatched(RelativePath);

    [GeneratedRegex("S(?<season>[0-9]{1,2})E(?<episode>[0-9]{1,2})", RegexOptions.IgnoreCase)]
    private static partial Regex EpisodeRegex();

    [GeneratedRegex(@"\.(?<season>[0-9])(?<episode>[0-9]{2})\.", RegexOptions.IgnoreCase)]
    private static partial Regex ShortEpisodeRegex();

    private void Parse()
    {
        var folder = Path.GetDirectoryName(_file);
        _seriesName = (folder is not null ? Directory.GetParent(folder) : null)?.Name ?? "UNKNOWN";

        var match = EpisodeRegex().Match(FileName);
        if (match.Success)
        {
            _season = int.Parse(match.Groups["season"].Value);
            _episode = int.Parse(match.Groups["episode"].Value);
        }
        else
        {
            var shortMatch = ShortEpisodeRegex().Match(FileName);
            if (shortMatch.Success)
            {
                _season = int.Parse(shortMatch.Groups["season"].Value);
                _episode = int.Parse(shortMatch.Groups["episode"].Value);
            }
        }
    }

    public void Open()
    {
        try
        {
            Process.Start(new ProcessStartInfo(FullPath)
            {
                UseShellExecute = true
            });
            _metadataStore.RecordView(RelativePath);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ViewCount)));
        }
        catch (System.ComponentModel.Win32Exception)
        {
            System.Windows.MessageBox.Show(
                $"No application is associated with the file extension for '{FileName}'.",
                "Cannot Open File",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Warning);
        }
    }

    public void ResetViewCount()
    {
        _metadataStore.ResetView(RelativePath);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ViewCount)));
    }

    /// <summary>Re-raises metadata-backed properties after the store changed behind this entry (e.g. import).</summary>
    public void RefreshMetadata()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ViewCount)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LastWatched)));
    }
}

public class MetadataRoot
{
    public Dictionary<string, FileMetadata> Files { get; set; } = new();
}

public class FileMetadata
{
    public int ViewCount { get; set; }
    public DateTime? LastWatched { get; set; }
}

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

    public void ResetView(string relativePath) => ResetViews([relativePath]);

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
            catch
            {
                // Corrupt or unreadable — reset to empty metadata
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
