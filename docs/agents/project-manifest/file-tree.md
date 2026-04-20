# File Tree

```
recent-files-finder/
├── build.ps1                        # PowerShell build script (SDK check + Release build)
├── LastAdded.sln                    # Visual Studio solution
├── LICENSE
├── README.md
├── docs/
│   └── agents/
│       ├── implementation-history/  # Historical plan/synthesis docs from past migrations
│       ├── plans/                   # Plan documents
│       └── project-manifest/        # This manifest
├── LastAdded/
│   ├── App.xaml                     # WPF Application definition (startup URI → MainWindow)
│   ├── App.xaml.cs                  # Application code-behind (empty)
│   ├── LastAdded.csproj             # SDK-style project file targeting net10.0-windows
│   ├── MainWindow.xaml              # Main window UI: two DataGrids + filter button + Vues column
│   ├── MainWindow.xaml.cs           # All application logic: MainWindow, FileEntry, SeriesEntry, MetadataStore, MetadataRoot, FileMetadata
│   ├── bin/                         # Build output (Debug + Release)
│   └── obj/                         # Intermediate build artifacts

[Runtime-generated, not in source control]
Series/
└── .lastAdded.meta.json             # Per-file view count and last-watched metadata; created on first file open
```
