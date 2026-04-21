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
- `SeriesList_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)` — selects the row under the cursor on right-click (enables context menu to act on the correct series).
- `SeriesList_ResetViews_Click(object sender, RoutedEventArgs e)` — resets view counts for all `FileEntry` objects in the selected series.

**Named XAML elements:**

| Name | Type | Purpose |
|---|---|---|
| `FilesList` | `DataGrid` | Displays file entries (series name, episode, date, filename) |
| `SeriesList` | `DataGrid` | Displays series names for filtering |
| `BtnRemoveFilter` | `Button` | Clears the active series filter |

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
    public void ResetViewCount();          // Calls MetadataStore.ResetView, raises PropertyChanged(ViewCount)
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
    public MetadataStore(string basePath); // Resolves .lastAdded.meta.json path, loads from disk
    public string BasePath { get; }
    public int GetViewCount(string relativePath);
    public DateTime? GetLastWatched(string relativePath);
    public void RecordView(string relativePath); // Re-reads disk, increments count, sets timestamp, saves
    public void ResetView(string relativePath);   // Re-reads disk, removes entry for path, saves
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
