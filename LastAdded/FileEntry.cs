using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;

namespace LastAdded;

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
    public MetadataStore Store => _metadataStore;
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

    /// <summary>Opens the file with its associated application and records a view on success.</summary>
    public FileActionResult Open()
    {
        try
        {
            Process.Start(new ProcessStartInfo(FullPath)
            {
                UseShellExecute = true
            });
            _metadataStore.RecordView(RelativePath);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ViewCount)));
            return new FileActionResult(FileActionStatus.Success);
        }
        catch (Win32Exception ex)
        {
            return new FileActionResult(FileActionStatus.NoAssociatedApplication, ex.Message);
        }
    }

    /// <summary>Opens Windows Explorer with this file selected.</summary>
    public FileActionResult RevealInExplorer()
    {
        if (!File.Exists(_file))
        {
            return new FileActionResult(FileActionStatus.FileNotFound);
        }

        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{_file}\"")
            {
                UseShellExecute = true
            });
            return new FileActionResult(FileActionStatus.Success);
        }
        catch (Win32Exception ex)
        {
            return new FileActionResult(FileActionStatus.ExplorerUnavailable, ex.Message);
        }
    }

    /// <summary>Re-raises metadata-backed properties after the store changed behind this entry (e.g. import).</summary>
    public void RefreshMetadata()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ViewCount)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LastWatched)));
    }
}
