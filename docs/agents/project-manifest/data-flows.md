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
