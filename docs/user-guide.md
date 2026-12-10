# LastAdded User Guide

This guide covers everyday use of LastAdded: choosing the folders that hold your series, keeping track of what you have watched, and moving that history to another PC. The interface is available in English, German and French (see [Language](#language)). Menu and button names are given in English, with the German and French names in brackets where they differ.

## Storage folders

LastAdded only lists files from folders you have added yourself. Nothing is scanned automatically.

### Choosing your folders

Open **File ▸ Folders…** (Datei ▸ Ordner…, Fichier ▸ Dossiers…) to manage the list:

- **Add…** (Hinzufügen…, Ajouter…) adds a folder.
- **Edit…** (Ändern…, Modifier…) changes the selected folder (double-clicking an entry does the same).
- **Remove** (Entfernen, Supprimer) removes the entry from the list. Your files on disk are not touched.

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
3. Choose **Increase view counter** (Aufrufzähler erhöhen, Augmenter le compteur de vues).

The "Views" column (Aufrufe, Vues) updates and no file is opened.

## Moving your watch list to another PC

Because counters are stored per user on each machine, moving to a new PC means exporting them and importing them there.

1. On the old PC, choose **File ▸ Export views…** and save the JSON file.
2. Copy the file to the new PC.
3. On the new PC, add your storage folder(s) with **File ▸ Folders…**, then choose **File ▸ Import views…** and select the file.

Good to know:

- Import is a merge: entries from the file replace entries for the same episode, and all other existing entries are kept. An invalid file is rejected without changing anything.
- Entries are keyed by path relative to the storage folder, so the library can live at a different location on the new PC.
- With several storage folders, export and import ask which folder to use. Repeat the operation for each one.

## Language

The interface is shown in English by default. To change it, open **File ▸ Settings…** (Datei ▸ Einstellungen…, Fichier ▸ Paramètres…), choose English, Deutsch or Français and confirm with OK. The window reopens in the new language and rescans your folders. The choice is stored per user in `%LOCALAPPDATA%\LastAdded\settings.json`.

## Theme

The interface uses the dark theme by default. To change it, open **File ▸ Settings…**, pick Follow Windows, Light or Dark under Theme (Design, Thème) and confirm with OK. The theme changes immediately, without reopening the window. The choice is stored per user in `%LOCALAPPDATA%\LastAdded\settings.json`. With Follow Windows, the Windows setting is read when the app starts or when you confirm the settings dialog; later changes in Windows apply the next time.

Texts that come from Windows or .NET itself, such as the details of an error message, stay in the system language or in English.
