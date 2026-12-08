# Recent TV Series File Finder

Windows application that lists most recently added files from a `Series` subfolder, organized by Series name and season with filtering capabilities.

## Quick Start

- Place the executable in a folder, it will load episodes from the `Series` subfolder.
- It will display the most recently added video files (mkv, mp4, avi, mov, webm, wmv, flv, mpg/mpeg, m4v, ts/m2ts/mts, ogv, 3gp, divx, vob), grouped by series and season. Other file types are ignored.

## View counters

- Views are stored per user in `%LOCALAPPDATA%\LastAdded\`, so they work even when the tool runs from read-only storage such as a network share. Each library folder gets its own file.
- A `.lastAdded.meta.json` file from an earlier version (next to the media) is used as the starting point.
- To mark episodes as watched without opening them, select them (Ctrl/Shift for several, e.g. a whole season), right-click and choose **Augmenter le compteur de vues**.
- To move your watch list to another PC, use **Exporter les vues…** on the old PC and **Importer les vues…** on the new one. Importing merges: entries in the file replace existing ones for the same episode, all others are kept. Keys are paths relative to the `Series` folder, so the library may live at a different location on the new PC.

## Requirements

- [.NET 10 runtime](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).
