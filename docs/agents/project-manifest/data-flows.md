# Key Data Flows

## 1. Application Startup → File Discovery → Display

1. `App.xaml` sets `StartupUri="MainWindow.xaml"`, launching `MainWindow`.
2. `MainWindow()` constructor resolves the `Series/` subfolder relative to the executable directory.
   - If `Series/` does not exist, silently falls back to the base directory (no dialog).
3. `MainWindow.GetAllFiles(path)` recursively enumerates the video files (extension in `VideoExtensions`) under the target directory, sorted by **creation time descending** (newest first).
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
   - Re-reads the metadata file (`%LOCALAPPDATA%\LastAdded\meta-{hash}.json`) from disk (multi-instance support).
   - Increments `viewCount` and sets `lastWatched` to `DateTime.Now`.
   - Writes updated JSON back to disk (with `FileShare.None` lock). On failure `SaveFailed` is raised (one warning per session).
5. `FileEntry` raises `PropertyChanged` for `ViewCount` → DataGrid refreshes the "Vues" cell immediately.

## 5. Metadata Load at Startup

1. After the `Series/` path is resolved, `MainWindow()` instantiates `MetadataStore(path)`.
2. `MetadataStore` constructor reads the local metadata file `%LOCALAPPDATA%\LastAdded\meta-{hash}.json` (if it exists); otherwise it falls back to a legacy `.lastAdded.meta.json` in the target directory (migration, read-only).
3. If neither file exists, `MetadataStore` initializes to empty metadata (no crash).
4. If the file is corrupt or unreadable, the exception is caught and metadata resets to empty.
5. Each `FileEntry` constructed during the scan receives the shared `MetadataStore` reference.
6. `FileEntry.ViewCount` reads `MetadataStore.GetViewCount(relativePath)` on demand.

## 6. Reset View Counts (selection)

1. User right-clicks a row in `FilesList`.
2. `FilesList_PreviewMouseRightButtonDown` fires → resolves the `DataGridRow` under the cursor via `ItemsControl.ContainerFromElement` and sets `row.IsSelected = true`.
3. WPF shows the `ContextMenu` attached to `FilesList`; the user clicks "Réinitialiser les vues".
4. `FilesList_ResetViews_Click` collects all selected `FileEntry` objects (no-op if none; no confirmation dialog) and calls `MetadataStore.ResetViews(relativePaths)` once: one re-read of the metadata file, keys removed, written back.
5. Each selected `FileEntry.RefreshMetadata()` runs → the "Vues" cells refresh to `0`.

## 6b. Increase View Count (multi-select)

1. User selects one or more rows in `FilesList` (standard Ctrl/Shift multi-select, e.g. a whole season) and right-clicks inside the selection. Right-clicking outside it first replaces the selection with the clicked row.
2. User clicks "Augmenter le compteur de vues".
3. `FilesList_IncreaseViews_Click` collects the selected `FileEntry` objects and calls `MetadataStore.RecordViews(relativePaths)` once (one read-modify-write, `lastWatched` = now).
4. Each selected `FileEntry.RefreshMetadata()` runs so the "Vues" cells update. No file is opened.

## 7. Export Views

1. User clicks `BtnExport` ("Exporter les vues…").
2. `BtnExport_Click` shows a `SaveFileDialog` (default name `lastAdded-vues-{date}.json`); cancel → no-op.
3. `MetadataStore.Export(path)` re-reads the local metadata and writes it as JSON to the chosen path.
4. Success or failure is reported in a message box.

## 8. Import Views

1. User clicks `BtnImport` ("Importer les vues…") and picks a JSON file (typically exported on another PC).
2. `MetadataStore.Import(path)` parses the file; invalid JSON or a missing `files` object throws and leaves the store untouched.
3. Valid entries are merged into the freshly re-read local metadata (file wins per key, other entries kept) and saved.
4. `BtnImport_Click` calls `FileEntry.RefreshMetadata()` on every entry so the "Vues" column updates, then reports the imported count.
