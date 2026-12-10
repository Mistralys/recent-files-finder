# Constraints & Conventions

The rules below bind every agent changing this codebase. Reference material about the same areas lives in [architecture-notes.md](architecture-notes.md) and [data-flows.md](data-flows.md); only this document enforces anything.

## Directory Structure

- Take storage folders only from the "Folders…" dialog, persisted in `%LOCALAPPDATA%\LastAdded\settings.json`. Never reintroduce auto-loading of `Series/` or the executable directory (removed in v1.3.0).
- Treat a configured folder that no longer exists as skipped, and report it in the toolbar (`StatusText`).
- Identify a series by directory hierarchy: the file's grandparent folder name is the series name, under the layout `{SeriesName}/{Season}/filename`. Merge same-named series from different folders in the series list.
- List a file once when configured folders overlap; the first configured folder owns the file and its metadata.

## File Limits

- List video files only. Keep the allowed extensions in `MainWindow.VideoExtensions` (case-insensitive) and add a new format there. Ignore subtitles, images, `.nfo` and other files.
- Apply the video filter in `GetAllFiles` before the sort, so the file cap counts video files only.
- Load only the first 1000 files by creation time descending, across all configured folders combined. The cap is the hard-coded `MainWindow.FileLimit`; change it only on the user's instruction.

## Episode Parsing

- Match filenames against two regex patterns in this order: standard `S01E02` (case-insensitive), then short `.102.` (single-digit season, two-digit episode, dot-delimited).
- Default season and episode to `0` (shown as `S00E00`) when neither pattern matches. Do not treat this as a bug.

## File Opening

- Open files with `Process.Start` and `UseShellExecute = true`. .NET 5+ requires it for shell delegation.
- Keep UI out of `FileEntry`: its file actions return a `FileActionResult` and `MainWindow` shows any dialog.

## Build

- Build with the .NET 10 SDK. `build.ps1` installs it through `winget` when missing.
- Expect `build.ps1` to publish to `LastAdded/bin/Release/net10.0-windows/win-x64/publish/` and to delete that folder first. Never keep anything you need in it.
- Keep the newest changelog section headed `## vX.Y.Z - Title` at the top of `changelog.md`. The project file reads the version from it and the release workflow reads the section as the release notes.

## Loading

- Scan on a background thread (`Task.Run`). Create `FileEntry` and `MetadataStore` objects there, and never touch UI elements from it.
- Bind UI data only in `ApplyResult`.
- Treat a corrupt `settings.json` as "no folders"; it is overwritten on the next save.

## Color Theme

- Never hard-code a color in a window. Use the `DynamicResource` brushes declared in `App.xaml` (light defaults); `Theme.Apply` swaps their values for dark. Add a new brush to both `App.xaml` and `Theme.ApplyBrushes`.
- The theme is applied through the experimental `Application.ThemeMode` (.NET 10 Fluent theme); `WPF0001` is suppressed in the csproj for that reason.
- The `system` theme reads the Windows `AppsUseLightTheme` registry value when applied; it does not follow later Windows changes while the app runs.

## UI Language

- Keep every user-visible text in `LastAdded/Resources/Strings.resx` (English, the neutral default and fallback) with `Strings.de.resx` and `Strings.fr.resx`. Add each new text to all three files under the same key.
- Reach texts from XAML with `{local:Loc Key}` and from code with `Loc.Get` / `Loc.Format`. Never hard-code a UI string in XAML or code-behind.
- Add a language by adding a `Strings.{code}.resx` and an entry in `Loc.Languages`. English is the default; an unknown or missing language code means English.
- Texts resolve when a window is created. Do not rely on a language change reaching an open window; `MainWindow.ApplyLanguage` replaces the window instead.
- Leave technical text (exception messages, the "S00E00" episode label, the `dd.MM.yy HH:mm` date format) untranslated.
- Persist settings by read-modify-write (`Load`, change one property, `Save`) so one dialog never resets another's setting.

## Code Organization

- Put each type in its own file named after it, in the `LastAdded` namespace and the project folder (for example `FileEntry.cs`, `MetadataStore.cs`). `MainWindow.xaml.cs` holds only the `MainWindow` code-behind.
- Give a new dialog its own XAML + code-behind pair, as `FoldersWindow` has.
- Do not introduce MVVM, a services layer or dependency injection unless the user instructs it (root `AGENTS.md` records the code-behind, two-window design as the established architecture).
- Keep nullable reference types (`<Nullable>enable</Nullable>`) and implicit usings (`<ImplicitUsings>enable</ImplicitUsings>`) enabled project-wide.

## Metadata Storage

- Persist view count and last-watched timestamp per user in `%LOCALAPPDATA%\LastAdded\meta-{hash}.json`, one file per configured folder, where `{hash}` is the first 8 bytes (hex) of SHA-256 over the upper-cased full folder path.
- Never write to the media folder; it may be read-only network storage.
- Read the legacy `.lastAdded.meta.json` from the target directory only when the local file does not exist. Never modify or delete the legacy file; the first save creates the local file.
- Use the store's JSON format for import and export. Merge on import (file entries replace same-key entries, other entries are kept) and reject invalid files without changing the store.
- Key the JSON by relative paths from the target directory root, with forward slashes, so exports work on another PC.
- Serialise JSON with `WriteIndented = true` and `PropertyNamingPolicy = JsonNamingPolicy.CamelCase`.
- Perform writes as a read-modify-write: re-read the file from disk before each write and write with `FileShare.None`. Do not rely on this for full atomicity; it suits a low-concurrency desktop tool.
- Raise `MetadataStore.SaveFailed` when the file cannot be written, and show one warning per session in `MainWindow`. Skip persistence and keep the application running.
- Treat a corrupt or unreadable metadata file as empty in `Load()` without reporting it to the user (debug output only); it is overwritten on the next save.
