using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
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

            var entry = new FileEntry(file);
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

public partial class FileEntry
{
    private readonly string _file;
    private string _seriesName = "UNKNOWN";
    private int _season;
    private int _episode;

    public FileEntry(string file)
    {
        _file = file;
        Parse();
    }

    public string FileName => Path.GetFileName(_file);
    public string SeriesName => _seriesName;
    public string Episode => string.Format("S{0:D2}E{1:D2}", _season, _episode);
    public DateTime CreationTime => File.GetCreationTime(_file);
    public string FullPath => _file;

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
        Process.Start(new ProcessStartInfo(FullPath)
        {
            UseShellExecute = true
        });
    }
}
