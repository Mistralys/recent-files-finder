# Key Data Flows

## 1. Application Startup → Folder Scan → Display

1. `App.xaml` sets `StartupUri="MainWindow.xaml"`, launching `MainWindow`. The constructor does no scanning; the window appears at once with `LoadingOverlay` (indeterminate progress bar) visible.
2. `Window_Loaded` reads the configured folders from `SettingsStore` (`%LOCALAPPDATA%\LastAdded\settings.json`). There is **no automatic `Series/` discovery**.
   - No folders configured → `FoldersWindow` opens (flow 9); afterwards loading continues with whatever was saved. If still empty, `EmptyStateText` is shown.
3. `LoadAsync()` runs `ScanFolders` on a background thread:
   - Each existing folder gets its own `MetadataStore`; missing folders are collected (shown in `StatusText`).
   - The running number of video files found is reported to the loader (`LoadingCountText`) every 20 files via `IProgress<int>`.
   - Video files (extension in `VideoExtensions`) are enumerated recursively (`IgnoreInaccessible`), de-duplicated by path across folders, sorted by **creation time descending** (read once per file), and capped at **1000 files** in total.
   - Each `FileEntry` extracts the **series name** (grandparent directory name) and parses season/episode (`S01E02`, then `.102.`).
   - Unique series names are collected into a sorted list of `SeriesEntry`.
4. Back on the UI thread, `ApplyResult` binds `FilesList` (via `CollectionViewSource` over an `ObservableCollection<FileEntry>`) and `SeriesList`, then `LoadingOverlay` is hidden. A newer load supersedes an older one (`_loadVersion`).

## 2. Series Filtering

1. User selects a series in `SeriesList`.
2. `SeriesList_SelectionChanged` fires → calls `ItemList.Refresh()`.
3. The `CollectionViewSource` filter predicate checks `HasFilter`: if true, only shows `FileEntry` items whose `SeriesName` matches the selected `SeriesEntry.Name`.

## 3. Clear Filter

1. User clicks `BtnRemoveFilter` ("X" button).
2. `BtnRemoveFilter_Click` sets `SeriesList.SelectedItem = null`.
3. This triggers `SeriesList_SelectionChanged` → `ItemList.Refresh()` → filter predicate sees `HasFilter` is false → all files are shown.

## 4. Open File

1. User double-clicks a row in `FilesList`, or presses Enter on the focused row (`FilesList_PreviewKeyDown`, which opens `CurrentItem`).
2. `FilesList_MouseDoubleClick` reads the selected `FileEntry`.
3. `OpenEntry` calls `FileEntry.Open()`, which calls `Process.Start` with `UseShellExecute = true`, opening the file in the OS-default application. If no application is associated, `Open()` returns a `FileActionResult` with status `NoAssociatedApplication`, nothing is recorded, and `OpenEntry` shows a warning.
4. On success `FileEntry.Open()` calls `MetadataStore.RecordView(relativePath)`:
   - Re-reads the metadata file (`%LOCALAPPDATA%\LastAdded\meta-{hash}.json`) from disk (multi-instance support).
   - Increments `viewCount` and sets `lastWatched` to `DateTime.Now`.
   - Writes updated JSON back to disk (with `FileShare.None` lock). On failure `SaveFailed` is raised (one warning per session).
5. `FileEntry` raises `PropertyChanged` for `ViewCount` → DataGrid refreshes the "Views" cell immediately.

## 5. Metadata Load at Startup

1. For each existing configured folder, `ScanFolders` instantiates one `MetadataStore(folder)`.
2. `MetadataStore` constructor reads the local metadata file `%LOCALAPPDATA%\LastAdded\meta-{hash}.json` (if it exists); otherwise it falls back to a legacy `.lastAdded.meta.json` in the target directory (migration, read-only).
3. If neither file exists, `MetadataStore` initializes to empty metadata (no crash).
4. If the file is corrupt or unreadable, the exception is caught and metadata resets to empty.
5. Each `FileEntry` constructed during the scan receives the `MetadataStore` of its folder (`FileEntry.Store`).
6. `FileEntry.ViewCount` reads `MetadataStore.GetViewCount(relativePath)` on demand.

## 6. Reset View Counts (selection)

1. User selects one or more rows in `FilesList` and right-clicks.
2. `FilesList_PreviewMouseRightButtonDown` fires → resolves the `DataGridRow` under the cursor via `ItemsControl.ContainerFromElement` and remembers its entry (used by "reveal in Explorer"). If the row is already selected, the selection is kept so the menu acts on every selected row; otherwise the selection is cleared and replaced by that row (`row.IsSelected = true`). Right-clicking outside any row changes nothing.
3. WPF shows the `ContextMenu` attached to `FilesList`; the user clicks "Reset views".
4. `FilesList_ResetViews_Click` collects all selected `FileEntry` objects (no-op if none; no confirmation dialog) and calls `MetadataStore.ResetViews(relativePaths)` once per `MetadataStore` involved (selected rows are grouped by their `FileEntry.Store`): one re-read of that store's metadata file, keys removed, written back.
5. Each selected `FileEntry.RefreshMetadata()` runs → the "Views" cells refresh to `0`.

## 6b. Increase View Count (multi-select)

1. User selects one or more rows in `FilesList` (standard Ctrl/Shift multi-select, e.g. a whole season) and right-clicks inside the selection. Right-clicking outside it first replaces the selection with the clicked row.
2. User clicks "Increase view counter".
3. `FilesList_IncreaseViews_Click` collects the selected `FileEntry` objects and calls `MetadataStore.RecordViews(relativePaths)` once per `MetadataStore` involved (grouped by `FileEntry.Store`; one read-modify-write each, `lastWatched` = now).
4. Each selected `FileEntry.RefreshMetadata()` runs so the "Views" cells update. No file is opened.

## 6c. Reveal in Explorer

1. User right-clicks a row in `FilesList`; `FilesList_PreviewMouseRightButtonDown` remembers the row under the cursor.
2. User clicks "Show in Explorer" → `FileEntry.RevealInExplorer()` launches `explorer.exe /select,"{path}"` and returns a `FileActionResult`. A missing file (`FileNotFound`) or a failed launch (`ExplorerUnavailable`) is reported by `FilesList_RevealInExplorer_Click` as a warning. No view is recorded.

## 7. Export Views

1. User chooses File ▸ "Export views…".
2. `MenuExport_Click` first resolves the store via `ChooseStore` (flow 9, step 4), then shows a `SaveFileDialog` (default name `lastAdded-views-{date}.json` (localized)); cancel → no-op.
3. `MetadataStore.Export(path)` re-reads the local metadata and writes it as JSON to the chosen path.
4. Success or failure is reported in a message box.

## 8. Import Views

1. User chooses File ▸ "Import views…"; `ChooseStore` resolves the target store (flow 9, step 4); the user picks a JSON file (typically exported on another PC).
2. `MetadataStore.Import(path)` parses the file; invalid JSON or a missing `files` object throws and leaves the store untouched.
3. Valid entries are merged into the freshly re-read local metadata (file wins per key, other entries kept) and saved.
4. `MenuImport_Click` calls `FileEntry.RefreshMetadata()` on every entry so the "Views" column updates, then reports the imported count.

## 9. Manage Storage Folders

1. User chooses File ▸ "Folders…" (or the dialog opens automatically on first start).
2. `FoldersWindow` lists the folders. **Add…** / **Edit…** use `OpenFolderDialog`; **Remove** removes the entry from the list only. Double-click edits. Duplicates are rejected.
3. OK → `SettingsStore.Save` writes `settings.json` (a failure is reported, the in-memory choice is not applied), then `LoadAsync()` rescans with the loader. Cancel → rescan of the saved list only.
4. Export/Import (flows 7/8) act on one folder's store: with several folders `ChooseStore` shows `FoldersWindow` in pick mode.

## 10. Change Language and Theme

1. At startup `App.OnStartup` reads `SettingsStore.Load().Language` and calls `Loc.SetLanguage` before the StartupUri window is created; a missing or unknown code means English.
2. User chooses File ▸ "Settings…"; `SettingsWindow` offers the languages in `Loc.Languages`, each in its own name.
3. OK with a different language → the setting is saved (a failure is reported, the language still applies to the session), then `MainWindow.ApplyLanguage` sets the language, opens a new `MainWindow` at the same position and size, and closes the old one. The new window rescans through the normal startup flow (flow 1). Cancel or an unchanged choice does nothing.
4. The same dialog offers the theme (Follow Windows, Light, Dark). At startup `App.OnStartup` calls `Theme.Apply` with the saved theme before the first window exists. A changed theme is saved together with the language and applied live through `Theme.Apply` (no window replacement); only a changed language replaces the window.

## 11. Show the About Window

1. User chooses Help ▸ "About…"; `MainWindow.MenuAbout_Click` opens `AboutWindow` modally with the main window as owner.
2. The dialog shows the product name, the assembly version (read from the assembly, which the project file takes from the newest `changelog.md` heading), a description, the license and a project-page link.
3. The link opens in the default browser through `Process.Start` with `UseShellExecute = true`; a failure to launch is ignored. The dialog has no settings and nothing is persisted.
