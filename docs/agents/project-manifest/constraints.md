# Constraints & Conventions

## Directory Structure

- The application expects a `Series/` subfolder in the same directory as the executable. If missing, it silently falls back to the base directory (no dialog); the binary is typically placed either above the `Series/` folder or inside it.
- Series are identified by **directory hierarchy**: each file's grandparent folder name is used as the series name. The expected layout is `Series/{SeriesName}/{Season}/filename`.

## File Limits

- Only video files are listed. `MainWindow.VideoExtensions` (case-insensitive) holds the allowed extensions: mkv, mp4, m4v, avi, mov, webm, wmv, flv, mpg, mpeg, ts, m2ts, mts, ogv, 3gp, divx, vob. Other files (subtitles, images, `.nfo`, etc.) are ignored. To support another format, add its extension to that set.
- The filter runs in `GetAllFiles` before the sort, so the 1000-file cap below counts video files only.
- Only the first **1000 files** (sorted by creation time descending) are loaded. This is a hard-coded limit in `MainWindow()`.

## Episode Parsing

- Filenames are matched against two regex patterns in order:
  1. Standard: `S01E02` (case-insensitive).
  2. Short: `.102.` (single-digit season, two-digit episode, delimited by dots).
- If neither pattern matches, season and episode default to `0` (displayed as `S00E00`).

## File Opening

- `FileEntry.Open()` uses `Process.Start` with `UseShellExecute = true`. This delegates to the OS shell and is required on .NET 5+.

## Build

- `build.ps1` targets .NET 10 SDK specifically. It will attempt to install it via `winget` if not found.
- Build output goes to `LastAdded/bin/Release/net10.0-windows/`.

## UI Language

- The UI labels are in **French** (e.g., "Dernières séries ajoutées", "Série", "Épisode", "Filtrer par série").

## Code Organization

- All classes (`MainWindow`, `FileEntry`, `SeriesEntry`, `MetadataStore`, `MetadataRoot`, `FileMetadata`) are in a single file: `MainWindow.xaml.cs`. There is no MVVM separation, no services layer, and no dependency injection.
- Nullable reference types are enabled project-wide (`<Nullable>enable</Nullable>`).
- Implicit usings are enabled (`<ImplicitUsings>enable</ImplicitUsings>`).

## Metadata Storage

- Per-file view count and last-watched timestamp are persisted per user in `%LOCALAPPDATA%\LastAdded\meta-{hash}.json`, where `{hash}` is the first 8 bytes (hex) of SHA-256 over the upper-cased full path of the resolved target directory (`Series/` or fallback). The media folder is **never written to** (it may be read-only network storage).
- Legacy migration: if the local file does not exist yet, `MetadataStore.Load()` reads `.lastAdded.meta.json` from the target directory instead. The first save creates the local file; the legacy file is never modified or deleted.
- Import/export uses the same JSON format as the store. Import is a merge (file entries replace same-key entries; other entries are kept); invalid files are rejected without changing the store.
- JSON keys are **relative paths** from the target directory root, using forward slashes for portability (this is what makes exports usable on another PC).
- JSON is formatted with `WriteIndented = true` and `PropertyNamingPolicy = JsonNamingPolicy.CamelCase`.
- Concurrent access (multiple instances) is handled via a read-modify-write pattern in `MetadataStore.RecordView()`. The file is re-read from disk before each write, and written with `FileShare.None`. This is adequate for a desktop tool with low concurrency; full atomicity is not guaranteed.
- If the metadata file cannot be written, `MetadataStore.SaveFailed` is raised and `MainWindow` shows a single warning per session (French); persistence is skipped but the application continues.
- A corrupt or unreadable metadata file is still silently treated as empty by `Load()` (and will be overwritten on the next save).
