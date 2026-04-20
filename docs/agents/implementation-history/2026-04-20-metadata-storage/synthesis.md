## Synthesis

### Completion Status
- Date: 2026-04-20
- Status: COMPLETE
- Completed by: Standalone Developer Agent

### Implementation Summary
- Added `MetadataStore`, `MetadataRoot`, and `FileMetadata` classes to `LastAdded/MainWindow.xaml.cs` (single-file convention preserved).
- `MetadataStore` loads, updates, and saves `.lastAdded.meta.json` in the resolved target directory using `System.Text.Json` with camelCase naming and indented output.
- `RecordView()` implements a read-modify-write pattern (re-reads from disk before writing) with `FileShare.None` locking for basic multi-instance protection.
- `FileEntry` extended to implement `INotifyPropertyChanged` with `ViewCount`, `LastWatched`, and `RelativePath` properties.
- `FileEntry.Open()` now calls `MetadataStore.RecordView()` and raises `PropertyChanged` for `ViewCount` after opening a file, so the DataGrid cell updates immediately.
- `MainWindow()` constructor instantiates `MetadataStore(path)` after path resolution and passes it to every `FileEntry`.
- Added "Vues" column (`DataGridTextColumn`, width 60, bound to `ViewCount`) to `MainWindow.xaml` between the "Date" and "Fichier" columns.

### Documentation Updates
- `api-surface.md`: Updated `FileEntry` signature (new constructor, `INotifyPropertyChanged`, new properties); added `MetadataStore`, `MetadataRoot`, `FileMetadata` class documentation.
- `data-flows.md`: Added flows 4 (Open File — now includes metadata recording) and 5 (Metadata Load at Startup).
- `constraints.md`: Added "Metadata Storage" section documenting `.lastAdded.meta.json` convention, key format, JSON options, concurrency caveat, and write-failure behaviour.
- `file-tree.md`: Updated `MainWindow.xaml` and `MainWindow.xaml.cs` descriptions; added runtime-generated `Series/.lastAdded.meta.json` annotation.

### Verification Summary
- Tests run: Manual build via `.\build.ps1`
- Static analysis run: None (no static analysis tool configured for this project)
- Result: PASS — `Build succeeded` with 0 errors, 0 warnings.

### Code Insights
- [low] (improvement) `LastAdded/MainWindow.xaml.cs` — `FileEntry.ViewCount` and `FileEntry.LastWatched` are computed properties that call into `MetadataStore` on every read. For a 1000-row DataGrid this is called frequently during scrolling and sorting. Consider caching the value in a backing field and only invalidating it after `RecordView()`. Not a practical concern at this scale but worth noting for future sorting features.
- [low] (debt) `LastAdded/MainWindow.xaml.cs` — `MetadataStore.RecordView()` performs synchronous disk I/O on the UI thread (triggered by `FileEntry.Open()`). For a desktop tool with infrequent opens this is acceptable, but if the `Series/` folder is on a network share, the write could block the UI momentarily. A fire-and-forget `Task.Run` could mitigate this in a future pass.
- [low] (improvement) `LastAdded/MainWindow.xaml.cs` — The `MetadataStore.Load()` method silently swallows all exceptions. Logging the exception (even to `Debug.Print`) would aid diagnostics when a corrupt file is silently discarded.

### Additional Comments
- The `public` accessibility on `MetadataStore`, `MetadataRoot`, and `FileMetadata` was required because `FileEntry` (the consumer) is a `public partial class` — C# does not permit a public constructor to accept parameters of a less-accessible type. This is a minor quirk of the single-file architecture; the classes have no meaningful external consumers.
- The "Vues" column is visible by default (unlike the existing "Fichier" column which is `Collapsed`). This matches the plan's intent to display view counts in the grid.
