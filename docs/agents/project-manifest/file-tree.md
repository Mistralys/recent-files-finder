# File Tree

```
recent-files-finder/
├── build.ps1                        # PowerShell build script (SDK check + Release build)
├── LastAdded.sln                    # Visual Studio solution
├── LICENSE
├── README.md                        # Landing page: pitch, features, requirements, quick start; links the user guide, changelog, LICENSE and the Releases page
├── changelog.md                     # Version history; its newest "## vX.Y.Z" heading supplies the assembly version and the GitHub release notes
├── .github/
│   └── workflows/
│       └── release.yml              # On a version tag: publishes win-x64 and attaches a zip to a GitHub Release
├── docs/
│   ├── user-guide.md                # End-user guide: storage folders, listed file types, view counters, moving the watch list to another PC
│   └── agents/
│       ├── implementation-history/  # Historical plan/synthesis docs, one folder per completed plan
│       └── project-manifest/        # This manifest
├── LastAdded/
│   ├── App.xaml                     # WPF Application definition (startup URI → MainWindow)
│   ├── App.xaml.cs                  # Application code-behind (empty)
│   ├── LastAdded.csproj             # SDK-style project file targeting net10.0-windows
│   ├── Arrioch-Senary-Drive-Drive-Windows.ico  # Application icon
│   ├── FoldersWindow.xaml           # Storage folder manager dialog (also used as folder picker)
│   ├── FoldersWindow.xaml.cs        # FoldersWindow code-behind (add / edit / remove / pick)
│   ├── SettingsWindow.xaml          # Settings dialog (UI language, color theme)
│   ├── SettingsWindow.xaml.cs       # SettingsWindow code-behind
│   ├── AboutWindow.xaml             # About dialog (name, version, description, license, project link)
│   ├── AboutWindow.xaml.cs          # AboutWindow code-behind
│   ├── MainWindow.xaml              # Main window UI: menu bar (File, Help), file and series DataGrids, filter button, loading overlay
│   ├── MainWindow.xaml.cs           # MainWindow code-behind only
│   ├── FileEntry.cs                 # One listed file: parsed series/episode, view count, open / reveal
│   ├── FileActionResult.cs          # Outcome of opening / revealing a file; MainWindow shows the dialogs
│   ├── FileActionStatus.cs          # Outcome categories used by FileActionResult
│   ├── SeriesEntry.cs               # One series and its entries
│   ├── ScanResult.cs                # Outcome of scanning the storage folders
│   ├── AppSettings.cs               # Settings data (storage folder list, UI language, theme)
│   ├── Loc.cs                       # UI text lookup and active language
│   ├── LocExtension.cs              # {local:Loc Key} XAML markup extension
│   ├── LanguageOption.cs            # A selectable language (code + native name)
│   ├── Theme.cs                     # Applies Light/Dark/System: Fluent ThemeMode plus the app brushes
│   ├── ThemeOption.cs               # A selectable theme (code + localized name)
│   ├── Resources/
│   │   ├── Strings.resx             # UI texts, English (neutral default)
│   │   ├── Strings.de.resx          # German translation
│   │   └── Strings.fr.resx          # French translation
│   ├── SettingsStore.cs             # Persists settings.json
│   ├── MetadataStore.cs             # Per-library metadata persistence, export / import
│   ├── MetadataRoot.cs              # Metadata JSON root (file map)
│   ├── FileMetadata.cs              # Metadata JSON entry (view count, last watched)
│   ├── bin/                         # Build output (Debug + Release)
│   └── obj/                         # Intermediate build artifacts

[Runtime-generated, not in source control]
%LOCALAPPDATA%/LastAdded/
├── settings.json                    # Configured storage folders, UI language and theme
└── meta-{hash}.json                 # Per-file view count and last-watched metadata; one file per library root (hash of its full path)

{configured storage folder}/
└── .lastAdded.meta.json             # LEGACY (pre-1.2): read once as a migration source if no local file exists; never written anymore
```
