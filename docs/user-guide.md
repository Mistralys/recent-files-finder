# LastAdded User Guide

This guide covers everyday use of LastAdded: choosing the folders that hold your series, keeping track of what you have watched, and moving that history to another PC. The application interface is in French, so menu and button names are given exactly as they appear on screen.

## Storage folders

LastAdded only lists files from folders you have added yourself. Nothing is scanned automatically.

### Choosing your folders

Open **Fichier ▸ Dossiers…** to manage the list:

- **Ajouter…** adds a folder.
- **Modifier…** changes the selected folder (double-clicking an entry does the same).
- **Supprimer** removes the entry from the list. Your files on disk are not touched.

Adding the same folder twice is rejected. Confirm with OK to save the list and rescan; Cancel rescans the previously saved list.

On the first start, the dialog opens by itself, since no folder is configured yet. If a configured folder no longer exists, it is skipped and the toolbar reports it.

The list of folders is stored per user in `%LOCALAPPDATA%\LastAdded\settings.json`.

### Expected folder layout

Inside each storage folder, organise your media as:

```
{Series}/{Season}/file
```

The series name is taken from the folder two levels above the file. If the same series name appears in several storage folders, those entries are merged into a single series in the list.

### Listed file types

Only video files are listed:

mkv, mp4, avi, mov, webm, wmv, flv, mpg/mpeg, m4v, ts/m2ts/mts, ogv, 3gp, divx, vob

Other files (subtitles, images, `.nfo` and so on) are ignored.

## View counters

LastAdded keeps a view counter for each episode.

### Where counters are stored

Counters are stored per user in `%LOCALAPPDATA%\LastAdded\`, not next to your media. This means they work even when the storage folder is read-only, such as a network share. Each storage folder has its own counter file.

If you used an earlier version that wrote a `.lastAdded.meta.json` file next to your media, that file is read as the starting point the first time. It is never modified or deleted.

### Marking episodes as watched without opening them

1. Select the episodes. Use Ctrl or Shift to select several, for example a whole season.
2. Right-click inside the selection.
3. Choose **Augmenter le compteur de vues**.

The "Vues" column updates and no file is opened.

## Moving your watch list to another PC

Because counters are stored per user on each machine, moving to a new PC means exporting them and importing them there.

1. On the old PC, choose **Fichier ▸ Exporter les vues…** and save the JSON file.
2. Copy the file to the new PC.
3. On the new PC, add your storage folder(s) with **Fichier ▸ Dossiers…**, then choose **Fichier ▸ Importer les vues…** and select the file.

Good to know:

- Import is a merge: entries from the file replace entries for the same episode, and all other existing entries are kept. An invalid file is rejected without changing anything.
- Entries are keyed by path relative to the storage folder, so the library can live at a different location on the new PC.
- With several storage folders, export and import ask which folder to use. Repeat the operation for each one.
