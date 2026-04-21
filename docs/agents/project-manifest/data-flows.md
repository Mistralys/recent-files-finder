# Key Data Flows

## 1. Application Startup → File Discovery → Display

1. `App.xaml` sets `StartupUri="MainWindow.xaml"`, launching `MainWindow`.
2. `MainWindow()` constructor resolves the `Series/` subfolder relative to the executable directory.
   - If `Series/` does not exist, shows a warning dialog and falls back to the base directory.
3. `MainWindow.GetAllFiles(path)` recursively enumerates all files under the target directory, sorted by **creation time descending** (newest first).
4. The first **1000 files** are parsed into `FileEntry` objects. Each `FileEntry`:
   - Extracts the **series name** from the grandparent directory name.
   - Parses the **season and episode** numbers from the filename using two regex patterns (`S01E02` standard format, then `.102.` short format as fallback).
5. Unique series names are collected into a `SortedDictionary<string, SeriesEntry>`.
6. `FilesList` DataGrid is bound to a `CollectionViewSource` wrapping the `ObservableCollection<FileEntry>`.
7. `SeriesList` DataGrid is bound to the sorted list of `SeriesEntry` objects.

## 2. Series Filtering

1. User selects a series in `SeriesList`.
2. `SeriesList_SelectionChanged` fires → calls `ItemList.Refresh()`.
3. The `CollectionViewSource` filter predicate checks `HasFilter`: if true, only shows `FileEntry` items whose `SeriesName` matches the selected `SeriesEntry.Name`.

## 3. Clear Filter

1. User clicks `BtnRemoveFilter` ("X" button).
2. `BtnRemoveFilter_Click` sets `SeriesList.SelectedItem = null`.
3. This triggers `SeriesList_SelectionChanged` → `ItemList.Refresh()` → filter predicate sees `HasFilter` is false → all files are shown.

## 4. Open File

1. User double-clicks a row in `FilesList`.
2. `FilesList_MouseDoubleClick` reads the selected `FileEntry`.
3. `FileEntry.Open()` calls `Process.Start` with `UseShellExecute = true`, opening the file in the OS-default application.
4. `FileEntry.Open()` calls `MetadataStore.RecordView(relativePath)`:
   - Re-reads `.lastAdded.meta.json` from disk (multi-instance support).
   - Increments `viewCount` and sets `lastWatched` to `DateTime.Now`.
   - Writes updated JSON back to disk (with `FileShare.None` lock).
5. `FileEntry` raises `PropertyChanged` for `ViewCount` → DataGrid refreshes the "Vues" cell immediately.

## 5. Metadata Load at Startup

1. After the `Series/` path is resolved, `MainWindow()` instantiates `MetadataStore(path)`.
2. `MetadataStore` constructor reads `.lastAdded.meta.json` from the target directory (if it exists).
3. If the file is missing, `MetadataStore` initializes to empty metadata (no crash).
4. If the file is corrupt or unreadable, the exception is caught and metadata resets to empty.
5. Each `FileEntry` constructed during the scan receives the shared `MetadataStore` reference.
6. `FileEntry.ViewCount` reads `MetadataStore.GetViewCount(relativePath)` on demand.

## 6. Reset Series View Counts

1. User right-clicks a row in `SeriesList`.
2. `SeriesList_PreviewMouseRightButtonDown` fires → resolves the `DataGridRow` under the cursor via `ItemsControl.ContainerFromElement` and sets `row.IsSelected = true` (provides visual feedback and primes `SelectedItem`).
3. WPF shows the `ContextMenu` attached to `SeriesList`.
4. User clicks "Réinitialiser les vues".
5. `SeriesList_ResetViews_Click` reads `SeriesList.SelectedItem` as `SeriesEntry`. If no series is selected, returns early (no-op).
6. For each `FileEntry` in `selectedSeries.Entries`, calls `entry.ResetViewCount()`:
   - `MetadataStore.ResetView(relativePath)`: re-reads `.lastAdded.meta.json`, removes the key for that file, writes back to disk.
   - `FileEntry` raises `PropertyChanged` for `ViewCount` → DataGrid refreshes the "Vues" cell to `0`.
