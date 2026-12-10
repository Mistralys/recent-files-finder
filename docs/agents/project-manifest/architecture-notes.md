# Architecture Notes

Cross-boundary contracts, the reasons behind design choices, and runtime substrate the tracked tree does not show. Per-class and per-method descriptions live in the code's own comments; this document holds only what no single file states. The rules that bind readers are in [constraints.md](constraints.md), and the paths through the system are in [data-flows.md](data-flows.md).

## Contracts

### Metadata JSON format

- **Producer / consumers:** `MetadataStore` (`LastAdded/MetadataStore.cs`) writes it for its local file (`meta-{hash}.json`), for exports, and reads it for the legacy `.lastAdded.meta.json`, local loads, and imports. `MetadataRoot` and `FileMetadata` (their own files) define its shape.
- **Contract:** the local file, the export file and the legacy file share one format, so an export from one PC imports on another and a legacy file migrates without conversion. Keys are paths relative to the configured folder root with forward slashes, which is what makes a file portable between machines with different drive letters or mount points. Property names are camelCase.
- **Source:** `docs/agents/implementation-history/2026-12-08-local-metadata-import-export/synthesis.md`.

### Metadata file naming

- **Producer / consumers:** `MetadataStore` (its file-name helper, used by the constructor) derives `meta-{hash}.json` from the configured folder's full path; `FileEntry.RelativePath` and `MetadataStore` agree on the relative key.
- **Contract:** the hash is computed over the upper-cased, separator-trimmed full path, so case and a trailing separator do not create a second store for the same folder. A library that moves to a different full path starts with an empty store; export and import carry the counters across.
- **Source:** `docs/agents/implementation-history/2026-12-08-local-metadata-import-export/synthesis.md` (known limitation) and the code in `MetadataStore`.

### Settings file

- **Producer / consumers:** `SettingsStore` writes and reads `%LOCALAPPDATA%\LastAdded\settings.json`; `MainWindow` loads it at startup and saves after `FoldersWindow` returns OK.
- **Contract:** the file also holds the UI `language` code (`en`, `de`, `fr`) and the `theme` code (`system`, `light`, `dark`); a missing or unknown language means English, a missing or unknown theme means `dark`. A missing or corrupt file means "no folders", and `Save` surfaces failures to the caller instead of swallowing them. The folder list is normalised through `SettingsStore.NormalizeFolder`, which `FoldersWindow` also uses.

### UI texts

- **Producer / consumers:** the `.resx` files in `LastAdded/Resources/` (neutral English plus `de` and `fr` satellites, embedded as `LastAdded.Resources.Strings`) are read by `Loc`; XAML reaches them through `LocExtension`.
- **Contract:** a key must exist in all three files. A missing translation falls back to English; a missing key shows the key itself. Format strings use positional `{0}` placeholders so a translation may reorder them.

## Per-method surprises

- `FileEntry.Open()` is not a pure launcher: after a successful launch it also records a view through `MetadataStore.RecordView` and raises `PropertyChanged` for `ViewCount`. A failed launch records nothing.
- `FileEntry.Open()` and `FileEntry.RevealInExplorer()` never show UI. They return a `FileActionResult` (`FileActionStatus` names the outcome, `Detail` carries the exception message), and `MainWindow` alone decides which dialog to show.
- `MetadataStore.RecordView`, `RecordViews` and `ResetViews` re-read the file from disk before every write, so a call can observe changes made by another running instance. The "Views" cell for a row reads the store on demand.
- `MetadataStore.Import` merges rather than replaces, and leaves the store untouched when the input is invalid.
- `FileEntry.RefreshMetadata()` only raises change notifications; after an import or a bulk view change callers must invoke it for the rows to repaint.

## Decisions and rationale

- **Metadata lives per user, not beside the media.** The original design wrote `.lastAdded.meta.json` into the media folder. Counters were lost when that folder was read-only network storage, and the failed write was swallowed. The store moved to `%LOCALAPPDATA%\LastAdded\`, the media folder is never written to, and failures raise `MetadataStore.SaveFailed`. Source: `docs/agents/implementation-history/2026-12-08-local-metadata-import-export/synthesis.md`.
- **One metadata store per configured folder.** This keeps existing `meta-{hash}.json` data valid when the same folder is re-added; the consequence is that export and import act on a single folder's store. Source: `docs/agents/implementation-history/2026-12-10-storage-folders-and-loader/synthesis.md`.
- **`MetadataStore`, `MetadataRoot` and `FileMetadata` are `public`.** `FileEntry` is a public class and C# does not allow a public constructor to take a less-accessible type. Source: `docs/agents/implementation-history/2026-04-20-metadata-storage/synthesis.md`.
- **Storage folders are user-configured with no auto-discovery.** Source: `docs/agents/implementation-history/2026-12-10-storage-folders-and-loader/synthesis.md`; the removal of the `Series/` auto-load is recorded in `changelog.md` under v1.3.0.
- **One type per file, flat in `LastAdded/`, no MVVM.** The layout that kept every non-window class in `MainWindow.xaml.cs` was dropped on 2026-12-10 at the project owner's preference; no rationale for the old layout exists. Subfolders and namespace changes were skipped as churn for a project this small. The code-behind, two-window design without MVVM remains the established architecture. Source: the user (layout preference) and `docs/agents/implementation-history/2026-12-10-split-model-classes/synthesis.md`.
- **Language switching recreates the main window.** XAML texts resolve once, when a window is created. Re-resolving live (binding to a notifying localizer) would touch every control for a rarely used setting, so `MainWindow.ApplyLanguage` opens a fresh window and closes the old one. Source: `docs/agents/implementation-history/2026-12-10-localization/synthesis.md`.
- **File actions return results instead of showing dialogs.** `FileEntry` stays free of UI and the dialog strings live in `MainWindow`. Source: `docs/agents/implementation-history/2026-12-10-split-model-classes/synthesis.md`.

## Runtime substrate

- `%LOCALAPPDATA%\LastAdded\` holds `settings.json` and the `meta-{hash}.json` files. None of it is tracked, and none is written during a build.
- A legacy `.lastAdded.meta.json` may exist inside a configured media folder. It is read once as a migration source and is never modified or deleted.
