# Recent TV Series File Finder

A Windows desktop app that shows your newest TV episodes first.

## What is it?

Recent TV Series File Finder scans the storage folders you choose and lists the most recently added video files, grouped by series and season. Instead of browsing a media library folder by folder, you see what arrived lately and open it with a double-click. The interface is available in English (default), German and French; pick the language and a light or dark theme in **File ▸ Settings…**.

## Features

- Browse the newest episodes first, sorted by the date they were added.
- Combine several storage folders in one list.
- Narrow the list to a single series, then clear the filter to see everything again.
- Open an episode in your default player with a double-click or Enter.
- Reveal an episode in Windows Explorer from the right-click menu.
- Keep track of how many times you watched each episode, and mark a whole season as watched without opening it.
- Switch the interface between English, German and French.
- Move your watch list to another PC with export and import.
- Keep view counters working when the library sits on read-only storage such as a network share.

## Requirements

- Windows
- [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) to run the app
- PowerShell 5.1+ and the .NET 10 SDK to build it yourself (`build.ps1` tries to install the SDK through `winget` when it is missing)

## Quick Start

```powershell
git clone https://github.com/Mistralys/recent-files-finder.git
cd recent-files-finder
.\build.ps1
.\LastAdded\bin\Release\net10.0-windows\win-x64\publish\LastAdded.exe
```

On the first start, the **Folders…** dialog opens by itself. Add the folder that holds your series (laid out as `{Series}/{Season}/file`), confirm with OK, and the episode list fills in behind a loading indicator.

Prebuilt zip packages are published on the [Releases page](https://github.com/Mistralys/recent-files-finder/releases).

## Learn More

| Resource | Description |
|----------|-------------|
| [User Guide](docs/user-guide.md) | Storage folders, supported file types, view counters, and moving your watch list to another PC. |
| [Changelog](changelog.md) | What changed in each version. |
| [License](LICENSE) | Terms of use. |
