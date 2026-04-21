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
    private ICollectionView ItemList = null!;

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
            MessageBox.Show(
                $"Series folder not found:\n{path}\n\nShowing all files in base directory.",
                "Folder Not Found",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            path = AppDomain.CurrentDomain.BaseDirectory;
        }

        var files = GetAllFiles(path);
        Debug.Print("Path: {0}", path);

        var metadataStore = new MetadataStore(path);
        var fileEntries = new ObservableCollection<FileEntry>();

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

        var files = Directory.GetFiles(directory, "*.*", SearchOption.AllDirectories).ToList();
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
        if (row != null)
        {
            row.IsSelected = true;
        }
    }

    private void FilesList_ResetViews_Click(object sender, RoutedEventArgs e)
    {
        if (FilesList.SelectedItem is not FileEntry selectedFile)
        {
            return;
        }

        selectedFile.ResetViewCount();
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

    private readonly string _jsonPath;
    private MetadataRoot _data;

    public MetadataStore(string basePath)
    {
        BasePath = basePath;
        _jsonPath = Path.Combine(basePath, ".lastAdded.meta.json");
        _data = Load();
    }

    public string BasePath { get; }

    public int GetViewCount(string relativePath) =>
        _data.Files.TryGetValue(relativePath, out var meta) ? meta.ViewCount : 0;

    public DateTime? GetLastWatched(string relativePath) =>
        _data.Files.TryGetValue(relativePath, out var meta) ? meta.LastWatched : null;

    public void RecordView(string relativePath)
    {
        _data = Load();

        if (!_data.Files.TryGetValue(relativePath, out var meta))
        {
            meta = new FileMetadata();
            _data.Files[relativePath] = meta;
        }

        meta.ViewCount++;
        meta.LastWatched = DateTime.Now;

        Save();
    }

    public void ResetView(string relativePath)
    {
        _data = Load();
        _data.Files.Remove(relativePath);
        Save();
    }

    private MetadataRoot Load()
    {
        try
        {
            if (File.Exists(_jsonPath))
            {
                var json = File.ReadAllText(_jsonPath);
                return JsonSerializer.Deserialize<MetadataRoot>(json, JsonOptions) ?? new MetadataRoot();
            }
        }
        catch
        {
            // Corrupt or unreadable — reset to empty metadata
        }

        return new MetadataRoot();
    }

    private void Save()
    {
        try
        {
            var json = JsonSerializer.Serialize(_data, JsonOptions);
            using var stream = new FileStream(_jsonPath, FileMode.Create, FileAccess.Write, FileShare.None);
            using var writer = new StreamWriter(stream, System.Text.Encoding.UTF8);
            writer.Write(json);
        }
        catch
        {
            // Silently skip persistence if write fails (e.g., read-only media)
        }
    }
}
