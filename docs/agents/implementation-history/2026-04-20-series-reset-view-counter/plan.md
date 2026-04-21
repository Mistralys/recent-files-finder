# Plan

## Summary

Add a right-click context menu to the `SeriesList` DataGrid that lets the user reset the "Vues" (view count) for all file entries belonging to the selected series. Right-clicking a series row reveals a single menu item "Réinitialiser les vues". Clicking it zeroes the persisted view counts for every `FileEntry` under that series and immediately refreshes the "Vues" column in `FilesList`.

---

## Architectural Context

All logic lives in two files:

- `LastAdded/MainWindow.xaml` — XAML layout and bindings.
- `LastAdded/MainWindow.xaml.cs` — all classes in a single file: `MainWindow`, `SeriesEntry`, `FileEntry`, `MetadataStore`, `MetadataRoot`, `FileMetadata`.

Relevant existing patterns:
- **View-count recording** is handled by `MetadataStore.RecordView(string relativePath)`, which uses a read-modify-write pattern (re-reads JSON from disk before every write).
- **UI refresh after count change** is done in `FileEntry.Open()` by raising `PropertyChanged` for `ViewCount`. The `FilesList` DataGrid reacts via data binding.
- **Series → files relationship** is stored in `SeriesEntry.Entries` (`IReadOnlyList<FileEntry>`), built at startup in `MainWindow()`.
- **French UI** is mandatory — all new user-visible text must be in French.

---

## Approach / Architecture

1. **`MetadataStore`** — add a `ResetView(string relativePath)` method that removes the entry from `_data.Files` using the same read-modify-write pattern as `RecordView`.
2. **`FileEntry`** — add a `ResetViewCount()` public method that calls `_metadataStore.ResetView(RelativePath)` and raises `PropertyChanged` for `ViewCount`.
3. **`MainWindow.xaml`** — attach a `ContextMenu` to `SeriesList` containing one `MenuItem` ("Réinitialiser les vues"), and wire a `PreviewMouseRightButtonDown` handler to auto-select the row under the cursor before the menu appears.
4. **`MainWindow.xaml.cs`** — add two event handlers: one for `PreviewMouseRightButtonDown` (row selection) and one for the menu item `Click` (iterate `SeriesEntry.Entries`, call `ResetViewCount()` on each).

This approach is minimal and consistent with existing patterns: no new files, no new classes, no MVVM.

---

## Rationale

- **Read-modify-write in `ResetView`**: mirrors `RecordView` exactly, maintaining the multi-instance safety convention.
- **`PropertyChanged` in `ResetViewCount`**: mirrors `Open()`, allowing the DataGrid to refresh without any explicit rebinding.
- **`PreviewMouseRightButtonDown` to pre-select the row**: WPF DataGrid does not select rows on right-click by default. Pre-selecting makes the handler simple (`SeriesList.SelectedItem`) and gives the user clear visual feedback.
- **Scope = series (all files)**: The `SeriesList` item represents a series, not an individual file. Resetting at the series level is the only coherent action for this list. Individual file resets could be a future addition on `FilesList`.

---

## Detailed Steps

1. **`MetadataStore`** — add `ResetView(string relativePath)` after `RecordView`:
   ```csharp
   public void ResetView(string relativePath)
   {
       _data = Load();
       _data.Files.Remove(relativePath);
       Save();
   }
   ```

2. **`FileEntry`** — add `ResetViewCount()` after `Open()`:
   ```csharp
   public void ResetViewCount()
   {
       _metadataStore.ResetView(RelativePath);
       PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ViewCount)));
   }
   ```

3. **`MainWindow.xaml`** — add to the `SeriesList` DataGrid element:
   - Attribute: `PreviewMouseRightButtonDown="SeriesList_PreviewMouseRightButtonDown"`
   - Child element:
     ```xml
     <DataGrid.ContextMenu>
         <ContextMenu>
             <MenuItem Header="Réinitialiser les vues" Click="SeriesList_ResetViews_Click"/>
         </ContextMenu>
     </DataGrid.ContextMenu>
     ```

4. **`MainWindow.xaml.cs`** — add two handlers inside `MainWindow`:
   ```csharp
   private void SeriesList_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
   {
       var row = ItemsControl.ContainerFromElement(SeriesList, e.OriginalSource as DependencyObject) as DataGridRow;
       if (row != null)
       {
           row.IsSelected = true;
       }
   }

   private void SeriesList_ResetViews_Click(object sender, RoutedEventArgs e)
   {
       if (SeriesList.SelectedItem is not SeriesEntry selectedSeries)
       {
           return;
       }

       foreach (var entry in selectedSeries.Entries)
       {
           entry.ResetViewCount();
       }
   }
   ```

---

## Dependencies

- No new NuGet packages.
- No new files.

---

## Required Components

- `LastAdded/MainWindow.xaml` — XAML changes (context menu, event handler attribute).
- `LastAdded/MainWindow.xaml.cs` — code-behind changes (two handlers, one new `FileEntry` method, one new `MetadataStore` method).

---

## Assumptions

- "Series list" refers to `SeriesList` (the right-panel DataGrid used for filtering), not `FilesList`.
- Resetting at the series level means resetting view counts for **all** `FileEntry` objects registered under that `SeriesEntry`.
- The reset does not touch `LastWatched`; only `ViewCount` is zeroed (the entry is removed from the JSON, so both fields reset, which is acceptable since `LastWatched` is stored-only and not displayed).

---

## Constraints

- French UI: the menu item label must be "Réinitialiser les vues".
- Single-file code organization: all additions go in `MainWindow.xaml.cs`.
- No MVVM. No `ICommand`. Handlers directly in code-behind.
- The `FileShare.None` write pattern in `Save()` is reused unchanged.

---

## Out of Scope

- Adding a reset option to individual file entries in `FilesList`.
- Confirmation dialog before resetting (not warranted for a desktop tool, and adds unnecessary friction).
- Resetting `LastWatched` independently of `ViewCount`.

---

## Acceptance Criteria

- Right-clicking any row in `SeriesList` opens a context menu with a single item "Réinitialiser les vues".
- Right-clicking an empty area of `SeriesList` shows the context menu but the click handler is a no-op (no series selected → guard returns early).
- After clicking "Réinitialiser les vues", all "Vues" cells in `FilesList` for the affected series display `0`.
- The `.lastAdded.meta.json` file no longer contains entries for the reset series files after the operation.
- View counts for other series are unaffected.
- The series selection in `SeriesList` is updated visually when the user right-clicks (row becomes selected).

---

## Testing Strategy

No automated test framework exists. Manual verification:

1. Run the application against a `Series/` folder with multiple series.
2. Double-click several files in different series to accumulate view counts.
3. Right-click a series row in `SeriesList` and verify the context menu appears.
4. Click "Réinitialiser les vues" and verify the "Vues" column resets to `0` for all files in that series.
5. Confirm files from other series retain their view counts.
6. Inspect `.lastAdded.meta.json` to confirm entries for the reset series files are removed.
7. Right-click on blank space in `SeriesList` and verify no error occurs.

---

## Risks & Mitigations

| Risk | Mitigation |
|------|------------|
| **Multiple `FileEntry` objects for the same file** (not currently possible but could arise from edge cases) | `MetadataStore.ResetView` calls `Load()` before each write; the loop calls it once per `FileEntry`, which is safe but results in multiple reads. For the current 1000-file cap this is negligible. |
| **Context menu shown on empty DataGrid rows** | The `SeriesList_ResetViews_Click` guard (`if (SeriesList.SelectedItem is not SeriesEntry)`) prevents any action when no valid series is selected. |
| **`_data` in `MetadataStore` is stale after multiple `ResetView` calls in a loop** | Each call to `ResetView` begins with `_data = Load()`, so each iteration re-reads the latest on-disk state. This is consistent with the existing `RecordView` pattern. |
