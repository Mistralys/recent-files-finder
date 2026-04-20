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

## FileEntry

```csharp
public partial class FileEntry
{
    public FileEntry(string file);
    public string FileName { get; }
    public string SeriesName { get; }
    public string Episode { get; }         // Formatted as "S00E00"
    public DateTime CreationTime { get; }
    public string FullPath { get; }
    public void Open();
}
```

**Source-generated regex patterns (private):**

| Method | Pattern | Purpose |
|---|---|---|
| `EpisodeRegex()` | `S(?<season>[0-9]{1,2})E(?<episode>[0-9]{1,2})` | Matches standard `S01E02` episode notation |
| `ShortEpisodeRegex()` | `\.(?<season>[0-9])(?<episode>[0-9]{2})\.` | Matches short `.102.` episode notation |
