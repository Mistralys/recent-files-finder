## Synthesis

### Completion Status
- Date: 2026-04-20
- Status: COMPLETE
- Completed by: Standalone Developer Agent

### Implementation Summary
- Added `MetadataStore.ResetView(string relativePath)`: follows the same read-modify-write pattern as `RecordView`; removes the file's key from `_data.Files` and saves.
- Added `FileEntry.ResetViewCount()`: calls `_metadataStore.ResetView(RelativePath)` then raises `PropertyChanged` for `ViewCount`, mirroring the pattern in `Open()`.
- Extended `SeriesList` DataGrid in `MainWindow.xaml` with a `ContextMenu` containing one `MenuItem` ("Réinitialiser les vues") and a `PreviewMouseRightButtonDown` attribute wired to a new handler.
- Added `SeriesList_PreviewMouseRightButtonDown` in `MainWindow.xaml.cs`: resolves the `DataGridRow` under the cursor via `ItemsControl.ContainerFromElement` and sets `row.IsSelected = true` before the context menu opens.
- Added `SeriesList_ResetViews_Click` in `MainWindow.xaml.cs`: guards on `SelectedItem` being a `SeriesEntry`, then iterates `selectedSeries.Entries` calling `ResetViewCount()` on each.

### Documentation Updates
- `docs/agents/project-manifest/api-surface.md`: added `ResetView` to `MetadataStore`, `ResetViewCount` to `FileEntry`, and the two new XAML event handlers to `MainWindow`.
- `docs/agents/project-manifest/data-flows.md`: added section **6. Reset Series View Counts** describing the full right-click → reset flow.

### Verification Summary
- Tests run: No automated test framework exists (project has none).
- Static analysis run: `.\build.ps1` (release build with `dotnet publish`).
- Result: PASS — build succeeded with no warnings or errors.

### Code Insights
- [low] (debt) `LastAdded/MainWindow.xaml.cs` — `MetadataStore.ResetView` is called once per `FileEntry` in a loop, each iteration re-reading the JSON from disk. For a series with many episodes this is redundant I/O. A future `ResetViews(IEnumerable<string> relativePaths)` bulk method could do a single read-modify-write cycle. Low priority given the 1000-file cap and typical series sizes.
- [low] (improvement) `LastAdded/MainWindow.xaml.cs` — `MetadataStore.RecordView` has the same single-entry read-modify-write pattern. If a batch reset ever lands, it would be natural to also add a bulk `RecordViews` method for symmetry, though there is no current use-case for it.
- [low] (convention) `LastAdded/MainWindow.xaml.cs` — `FileEntry.ViewCount` and `FileEntry.LastWatched` are computed properties that delegate to `MetadataStore` on every call. After a `ResetView` the in-memory `_data` in `MetadataStore` is updated (because `Load()` was called), so `GetViewCount` returns `0` correctly. This is implicitly correct but fragile: if `_data` were ever cached without a reload, the display would be stale. Worth noting in future if the caching strategy changes.

### Additional Comments
- Right-clicking empty space in `SeriesList` shows the context menu but `SelectedItem` will not have been set (no row to select), so `SeriesList_ResetViews_Click` exits via the guard clause — safe and consistent with the plan's acceptance criteria.
