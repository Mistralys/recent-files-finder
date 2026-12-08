# Changelog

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
