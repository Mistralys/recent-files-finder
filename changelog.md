# Changelog

## v1.3.0 - Configurable Folders, Themes and Languages (Breaking-XS)

**Storage folders are now set up in the app instead of being read from the Series folder.**
Several folders can be combined in one list, and the window opens immediately with a loading
indicator. The interface also gains a dark theme, a language setting and a menu bar.

- Folders: Replaced the automatic Series folder with folders configured via File ▸ Folders….
- Folders: Several storage folders can be combined in one list.
- Folders: Export/import asks which folder to use when more than one is configured.
- Folders: Folder settings are saved per user.
- Startup: The window appears immediately, with a loading indicator counting episodes found.
- Listing: An unreadable subfolder no longer aborts the scan; a missing folder is reported.
- Theme: Added a dark theme, used by default; choose Light, Dark or Follow Windows in settings.
- Language: The interface language can now be changed in settings; it now defaults to English.
- UI: Added a File menu that replaces the toolbar buttons, and a Help menu with an About window.
- UI: Added "Reveal in explorer" to the file context menu.
- UI: Pressing Enter in the file list opens the focused episode.
- UI: The series column takes all remaining width; the window starts about 20% wider.

### Breaking Changes

The `Series` folder is no longer loaded automatically, so the list starts empty after updating.
Open File ▸ Folders… and add your storage folder(s) once. The interface also now starts in
English instead of French; choose Français in File ▸ Settings… to switch back.

## v1.2.0 - Portable Metadata and Bulk View Counters

**View counters now work when the tool runs from read-only storage, such as a network share.**
Watch data is kept per user, and existing data is picked up automatically. Selected episodes
can be marked as watched in one go, and the watch list can be moved to another PC.

- Metadata: Fixed view counters failing on read-only storage; data is now stored per user.
- Metadata: Existing metadata next to the media is imported automatically as a starting point.
- Metadata: Added "Exporter les vues…" / "Importer les vues…" to move the watch list to another PC.
- Views: Added "Augmenter le compteur de vues" to add +1 to all selected episodes.
- Views: "Réinitialiser les vues" now applies to all selected episodes, not only the first.
- Views: A failure to save a counter is now reported once per session instead of being ignored.
- Listing: Only video files are listed; subtitles, images and other files are ignored.
- Startup: Removed the "Series folder not found" dialog; the tool falls back to its own folder.

## v1.1.0 - View Counters and Modernization
- Updated to .NET 10.
- Added a view counter for episodes.
- Metadata storage in `.lastAdded.meta.json` in the target folder.

## v1.0.0 - Initial release
- Initital release with filtering by series.
