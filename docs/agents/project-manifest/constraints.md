# Constraints & Conventions

## Directory Structure

- The application expects a `Series/` subfolder in the same directory as the executable. If missing, it falls back to the base directory with a user-visible warning.
- Series are identified by **directory hierarchy**: each file's grandparent folder name is used as the series name. The expected layout is `Series/{SeriesName}/{Season}/filename`.

## File Limits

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

- Per-file view count and last-watched timestamp are persisted in `.lastAdded.meta.json` in the root of the resolved target directory (`Series/` or fallback).
- JSON keys are **relative paths** from the target directory root, using forward slashes for portability.
- JSON is formatted with `WriteIndented = true` and `PropertyNamingPolicy = JsonNamingPolicy.CamelCase`.
- Concurrent access (multiple instances) is handled via a read-modify-write pattern in `MetadataStore.RecordView()`. The file is re-read from disk before each write, and written with `FileShare.None`. This is adequate for a desktop tool with low concurrency; full atomicity is not guaranteed.
- If the metadata file cannot be written (e.g., read-only media), the failure is silently swallowed — persistence is skipped but the application continues.
