# Tech Stack & Patterns

## Runtime & Language

| Item | Value |
|---|---|
| Runtime | .NET 10 (`net10.0-windows`) |
| Language | C# (latest — file-scoped namespaces, nullable reference types, source-generated regex, collection expressions) |
| UI Framework | WPF (Windows Presentation Foundation) |

## Architecture

- **Code-behind, two windows** — `MainWindow` carries the application logic; `FoldersWindow` (`FoldersWindow.xaml` + `.xaml.cs`) is the folder manager dialog, which also serves as a folder picker. No MVVM framework, no ViewModels, no dependency injection.
- **Plain model and store classes** — entries, settings and metadata stores and the scan result each live in their own file in `LastAdded/`; each window has its own XAML + code-behind pair. Light/dark theming uses the .NET 10 Fluent `Application.ThemeMode` plus theme-swapped brushes (`Theme`). UI texts come from `.resx` resources (English default, German, French) via `Loc` and `{local:Loc}`. File actions report their outcome through the `FileActionResult` record and `FileActionStatus` enum rather than showing UI.
- **No NuGet dependencies** — the project uses only the .NET SDK and WPF framework libraries.
- **No unit tests.**

## Build & Tooling

| Tool | Details |
|---|---|
| Solution file | `LastAdded.sln` (Visual Studio solution format v12) |
| Project file | `LastAdded/LastAdded.csproj` — SDK-style, `<UseWPF>true</UseWPF>` |
| Build script | `build.ps1` — PowerShell 5.1+; verifies .NET 10 SDK (installs via winget if missing), then runs `dotnet publish --configuration Release --runtime win-x64`; single-file publishing is set in the project file |
| Versioning | The assembly version is read from the newest `## vX.Y.Z` heading in `changelog.md` by the project file |
| Release workflow | `.github/workflows/release.yml` — on a `*.*.*` tag, publishes win-x64, zips it, and creates a GitHub Release whose notes are the newest changelog section |
| Output | `LastAdded/bin/Release/net10.0-windows/win-x64/publish/LastAdded.exe` (framework-dependent single-file; requires .NET 10 Desktop Runtime on target) |
| Package manager | NuGet (implicit via SDK — no explicit packages) |
