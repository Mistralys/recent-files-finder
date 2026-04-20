# Plan — Metadata Storage (View Count & Last Watched)


## Summary

Add per-file metadata tracking to LastAdded: a **view counter** (incremented each time a file is opened) and a **last watched timestamp** (set on each open). Metadata is persisted as `.lastAdded.meta.json` in the target `Series/` folder so that multiple application instances share the same data and the metadata travels with the files. The view count is displayed as a new column in the file list grid; the last watched date is stored but not displayed (reserved for future sorting).


## Architectural Context

- All logic lives in `LastAdded/MainWindow.xaml.cs` — single-file code-behind architecture.
- `FileEntry` represents a scanned file; its `Open()` method launches the file via `Process.Start`.
- The `Series/` path is resolved in `MainWindow()` and stored implicitly as the scan root.
- The UI is in French. DataGrid columns use French headers ("Série", "Épisode", "Date", "Fichier").
- The project has no external NuGet dependencies. `System.Text.Json` is available in-box from the .NET SDK.
- Nullable reference types and implicit usings are enabled.


## Approach / Architecture

### New class: `MetadataStore`

A lightweight class responsible for loading, updating, and saving the `.lastAdded.meta.json` file. Defined in `LastAdded/MainWindow.xaml.cs` alongside the existing classes (per single-file convention).

```
MetadataStore
├── Constructor(seriesPath)        → resolves JSON file path, loads from disk
├── GetViewCount(relativePath)     → returns int
├── GetLastWatched(relativePath)   → returns DateTime?
├── RecordView(relativePath)       → increments count, sets timestamp, saves
└── Save()                         → writes JSON to disk
```

### JSON schema (`.lastAdded.meta.json`)

```json
{
  "files": {
    "SeriesName/Season 1/Episode.S01E02.mkv": {
      "viewCount": 3,
      "lastWatched": "2026-04-20T14:30:00"
    }
  }
}
```

- Keys are **relative paths** from the `Series/` folder root, using forward slashes for JSON portability.
- This makes the metadata portable: if the `Series/` folder moves, paths remain valid.

### Integration points

1. **`MainWindow()` constructor** — instantiate `MetadataStore` with the resolved `Series/` path; pass it to each `FileEntry` during construction so entries can read their view count.
2. **`FileEntry`** — add `ViewCount` property (read from metadata); add `LastWatched` property (read from metadata, not displayed).
3. **`FileEntry.Open()`** — after `Process.Start`, call `MetadataStore.RecordView()` and raise `PropertyChanged` on `ViewCount` so the grid updates.
4. **`MainWindow.xaml`** — add a "Vues" (views) column bound to `ViewCount`.

### Concurrency handling

Since multiple instances may share the file, `RecordView()` will **re-read the file from disk before writing** (read-modify-write pattern). This is not fully atomic, but adequate for a desktop tool with rare concurrent opens. A file lock (`FileShare.None` during write) provides basic protection.


## Rationale

- **`System.Text.Json`** — in-box, no NuGet dependency needed, aligns with the zero-dependency constraint.
- **Relative paths as keys** — portable; the metadata file can move with the `Series/` folder.
- **Single JSON file** — simpler than per-series or per-file metadata; the 1000-file cap means the JSON stays small.
- **Read-modify-write on open** — metadata only changes on user action (double-click), so frequency is low.
- **`INotifyPropertyChanged` on `FileEntry`** — enables the DataGrid to reflect updated view counts immediately after opening a file, without a full refresh.
- **View count displayed, last watched stored only** — per user requirement; last watched reserved for future sorting.


## Detailed Steps

### Step 1 — Add `MetadataStore` class

Add to `LastAdded/MainWindow.xaml.cs`:

- Private inner data classes for JSON deserialization:
  - `MetadataRoot` with `Dictionary<string, FileMetadata> Files` property.
  - `FileMetadata` with `int ViewCount` and `DateTime? LastWatched` properties.
- `MetadataStore` class:
  - Constructor: accepts the `Series/` base path, computes `.lastAdded.meta.json` path, loads existing JSON (or initializes empty).
  - `string BasePath` — stored to compute relative paths.
  - `int GetViewCount(string relativePath)` — returns stored count or `0`.
  - `DateTime? GetLastWatched(string relativePath)` — returns stored timestamp or `null`.
  - `void RecordView(string relativePath)` — re-reads JSON from disk, increments count, sets `lastWatched` to `DateTime.Now`, writes back.
  - Private `Load()` and `Save()` methods using `System.Text.Json.JsonSerializer`.
  - JSON serialization options: `WriteIndented = true`, `PropertyNamingPolicy = JsonNamingPolicy.CamelCase`.

### Step 2 — Extend `FileEntry` with metadata awareness

Modify `FileEntry` in `LastAdded/MainWindow.xaml.cs`:

- Add `INotifyPropertyChanged` implementation to `FileEntry`.
- Add a constructor parameter or setter for `MetadataStore` reference and the Series base path.
- Add a computed `string RelativePath` that returns the file path relative to the Series base (forward slashes).
- Add `int ViewCount` property that reads from the `MetadataStore`.
- Add `DateTime? LastWatched` property that reads from the `MetadataStore`.
- Modify `Open()`: after `Process.Start`, call `_metadataStore.RecordView(RelativePath)`, then raise `PropertyChanged` for `ViewCount`.

### Step 3 — Wire `MetadataStore` into `MainWindow` constructor

Modify `MainWindow()` in `LastAdded/MainWindow.xaml.cs`:

- After resolving the `Series/` path, instantiate `MetadataStore(path)`.
- Pass the `MetadataStore` and base path to each `FileEntry` constructor (update call site in the `foreach` loop).

### Step 4 — Add "Vues" column to `MainWindow.xaml`

Modify `LastAdded/MainWindow.xaml`:

- Add a new `DataGridTextColumn` bound to `ViewCount` with header "Vues" after the "Date" column and before the "Fichier" column.
- Set a reasonable width (e.g., `60`), `IsReadOnly="True"`.

### Step 5 — Update manifest documents

- `api-surface.md`: Add `MetadataStore` class, `MetadataRoot`, `FileMetadata` data classes, new `FileEntry` properties (`ViewCount`, `LastWatched`, `RelativePath`), `INotifyPropertyChanged` on `FileEntry`.
- `data-flows.md`: Add new data flow for metadata load at startup and metadata update on file open.
- `constraints.md`: Document the `.lastAdded.meta.json` convention and concurrent-access caveat.
- `file-tree.md`: No new source files (single-file architecture preserved). Mention the runtime-generated `.lastAdded.meta.json` in the `Series/` folder description.


## Dependencies

- `System.Text.Json` — in-box with .NET 10, no NuGet package required.
- `System.ComponentModel.INotifyPropertyChanged` — in-box WPF interface.


## Required Components

- `LastAdded/MainWindow.xaml.cs` — new `MetadataStore`, `MetadataRoot`, `FileMetadata` classes; modifications to `FileEntry` and `MainWindow`.
- `LastAdded/MainWindow.xaml` — new DataGrid column.
- `docs/agents/project-manifest/api-surface.md` — manifest update.
- `docs/agents/project-manifest/data-flows.md` — manifest update.
- `docs/agents/project-manifest/constraints.md` — manifest update.
- `docs/agents/project-manifest/file-tree.md` — manifest update.


## Assumptions

- The `Series/` folder is writable by the application at runtime.
- `System.Text.Json` handles the JSON format without additional configuration beyond camelCase naming.
- Concurrent access is limited to a small number of desktop instances; the read-modify-write pattern with file locking is sufficient.
- When the base directory fallback is used (no `Series/` folder), the metadata file is created in the fallback directory instead.


## Constraints

- Single-file code organization must be preserved — all new classes go in `MainWindow.xaml.cs`.
- No external NuGet packages — `System.Text.Json` is SDK-built-in.
- UI language is French — the column header must be "Vues".
- The `.lastAdded.meta.json` filename is fixed and must be placed in the root of the resolved target directory.


## Out of Scope

- Displaying the last watched date in the UI (reserved for future sorting feature).
- Metadata migration or cleanup when files are deleted/moved.
- Conflict resolution beyond basic file locking.
- UI for resetting or editing metadata.
- Sorting by view count or last watched date.


## Acceptance Criteria

- Double-clicking a file in the grid increments its view count in `.lastAdded.meta.json` and updates the "Vues" column immediately.
- The `.lastAdded.meta.json` file is valid JSON, human-readable (indented), and uses camelCase property names.
- Relaunching the application loads existing metadata and displays correct view counts.
- A second instance of the application reading the same `Series/` folder sees updated metadata after the first instance opens a file.
- If `.lastAdded.meta.json` does not exist, it is created on first file open.
- If `.lastAdded.meta.json` is corrupt or unreadable, the application does not crash — it resets to empty metadata.
- The `lastWatched` timestamp is stored in the JSON for each opened file but is not shown in the UI.
- The application builds successfully with `.\build.ps1`.


## Testing Strategy

- **Manual functional test**: Launch the app, double-click a file, verify the "Vues" column updates to `1`. Double-click again, verify it shows `2`. Close and relaunch, verify the count persists.
- **Multi-instance test**: Launch two instances pointing to the same `Series/` folder. Open a file in instance A, then verify instance B shows the updated count after relaunch.
- **Corrupt file test**: Manually corrupt `.lastAdded.meta.json` (e.g., invalid JSON), launch the app, verify no crash and counts start from `0`.
- **Missing file test**: Delete `.lastAdded.meta.json`, launch the app, verify counts are `0` and the file is recreated on first open.
- **Build verification**: Run `.\build.ps1` and confirm successful compilation.


## Risks & Mitigations

| Risk | Mitigation |
|------|------------|
| **Concurrent write corruption** | Use `FileShare.None` lock during write; re-read before writing. Adequate for desktop tool with low concurrency. |
| **Large metadata file** | 1000-file cap limits entries. JSON for 1000 entries is ~50–100 KB — negligible. |
| **Corrupt JSON on disk** | Wrap deserialization in try-catch; fall back to empty metadata on failure. |
| **Relative path mismatch across OS path separators** | Normalize to forward slashes in JSON keys. |
| **`Series/` folder on read-only media** | Wrap file write in try-catch; silently skip persistence if write fails. |
