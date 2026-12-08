# Public API Surface

All classes are in namespace `LastAdded`, defined in `LastAdded/MainWindow.xaml.cs`.

---

## MainWindow : Window

```csharp
public partial class MainWindow : Window
{
    public MainWindow();
    public bool HasFilter { get; }
}
```

**XAML event handlers (private but UI-bound):**

- `FilesList_MouseDoubleClick(object sender, MouseButtonEventArgs e)` — opens selected file on double-click.
- `SeriesList_SelectionChanged(object sender, SelectionChangedEventArgs e)` — refreshes file list filter.
- `BtnRemoveFilter_Click(object sender, RoutedEventArgs e)` — clears series filter selection.
- `FilesList_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)` — right-click outside the current selection replaces it with the row under the cursor; right-click inside it keeps the (multi-)selection.
- `FilesList_IncreaseViews_Click(object sender, RoutedEventArgs e)` — adds one view to every selected `FileEntry` via `MetadataStore.RecordViews`, then refreshes those rows.
- `FilesList_ResetViews_Click(object sender, RoutedEventArgs e)` — resets the view counts of all selected `FileEntry` rows via `MetadataStore.ResetViews`, then refreshes them.
- `BtnExport_Click(object sender, RoutedEventArgs e)` — `SaveFileDialog`, then `MetadataStore.Export`; reports success or failure in a message box.
- `BtnImport_Click(object sender, RoutedEventArgs e)` — `OpenFileDialog`, then `MetadataStore.Import`; refreshes every `FileEntry` and reports the imported count or the failure.
- `OnMetadataSaveFailed(Exception ex)` — handler for `MetadataStore.SaveFailed`; shows one warning per session.

**Private static:** `VideoExtensions` (`HashSet<string>`, case-insensitive) — extensions accepted by `GetAllFiles`.

**Named XAML elements:**

| Name | Type | Purpose |
|---|---|---|
| `FilesList` | `DataGrid` | Displays file entries (series name, episode, date, filename) |
| `SeriesList` | `DataGrid` | Displays series names for filtering |
| `BtnRemoveFilter` | `Button` | Clears the active series filter |
| `BtnExport` | `Button` | "Exporter les vues…" — exports view metadata to a JSON file |
| `BtnImport` | `Button` | "Importer les vues…" — merges view metadata from a JSON file |

---

## SeriesEntry

```csharp
public class SeriesEntry
{
    public SeriesEntry(string name);
    public string Name { get; }
    public IReadOnlyList<FileEntry> Entries { get; }
    public void RegisterEntry(FileEntry entry);
}
```

---

## FileEntry : INotifyPropertyChanged

```csharp
public partial class FileEntry : INotifyPropertyChanged
{
    public FileEntry(string file, MetadataStore metadataStore);
    public event PropertyChangedEventHandler? PropertyChanged;
    public string FileName { get; }
    public string SeriesName { get; }
    public string Episode { get; }         // Formatted as "S00E00"
    public DateTime CreationTime { get; }
    public string FullPath { get; }
    public string RelativePath { get; }   // Path relative to MetadataStore.BasePath, forward slashes
    public int ViewCount { get; }         // Read from MetadataStore; displayed in "Vues" column
    public DateTime? LastWatched { get; } // Read from MetadataStore; stored only, not displayed
    public void Open();                   // Opens file, records view, raises PropertyChanged(ViewCount)
    public void ResetViewCount();          // Calls MetadataStore.ResetView, raises PropertyChanged(ViewCount); currently unused by the UI (reset goes through MetadataStore.ResetViews)
    public void RefreshMetadata();         // Raises PropertyChanged(ViewCount, LastWatched); used after an import
}
```

**Source-generated regex patterns (private):**

| Method | Pattern | Purpose |
|---|---|---|
| `EpisodeRegex()` | `S(?<season>[0-9]{1,2})E(?<episode>[0-9]{1,2})` | Matches standard `S01E02` episode notation |
| `ShortEpisodeRegex()` | `\.(?<season>[0-9])(?<episode>[0-9]{2})\.` | Matches short `.102.` episode notation |

---

## MetadataStore

```csharp
public class MetadataStore
{
    // storageDirectory defaults to %LOCALAPPDATA%\LastAdded; file name is meta-{hash of basePath}.json
    public MetadataStore(string basePath, string? storageDirectory = null);
    public event Action<Exception>? SaveFailed;   // Raised when the metadata file cannot be written
    public string BasePath { get; }
    public string StoragePath { get; }            // Full path of the metadata file in use
    public static string GetDefaultStorageDirectory();
    public void Export(string exportPath);        // Writes all metadata as JSON; throws on I/O failure
    public int Import(string importPath);         // Merges file into store (file wins per key), saves; returns entry count; throws JsonException/IOException, store untouched on invalid input
    public int GetViewCount(string relativePath);
    public DateTime? GetLastWatched(string relativePath);
    public void RecordView(string relativePath); // Re-reads disk, increments count, sets timestamp, saves
    public void RecordViews(IEnumerable<string> relativePaths); // Same, for many files in one read-modify-write; duplicates counted once
    public void ResetView(string relativePath);   // Re-reads disk, removes entry for path, saves
    public void ResetViews(IEnumerable<string> relativePaths); // Same, for many files in one read-modify-write
}
```

---

## MetadataRoot

```csharp
public class MetadataRoot
{
    public Dictionary<string, FileMetadata> Files { get; set; }
}
```

---

## FileMetadata

```csharp
public class FileMetadata
{
    public int ViewCount { get; set; }
    public DateTime? LastWatched { get; set; }
}
```
