# Tech Stack & Patterns

## Runtime & Language

| Item | Value |
|---|---|
| Runtime | .NET 10 (`net10.0-windows`) |
| Language | C# (latest — file-scoped namespaces, nullable reference types, source-generated regex, collection expressions) |
| UI Framework | WPF (Windows Presentation Foundation) |

## Architecture

- **Single-window code-behind** — all logic lives in `MainWindow.xaml.cs`. No MVVM framework, no ViewModels, no dependency injection.
- **Inline model classes** — `FileEntry` and `SeriesEntry` are defined in `MainWindow.xaml.cs` alongside the window code-behind.
- **No NuGet dependencies** — the project uses only the .NET SDK and WPF framework libraries.
- **No unit tests.**

## Build & Tooling

| Tool | Details |
|---|---|
| Solution file | `LastAdded.sln` (Visual Studio solution format v12) |
| Project file | `LastAdded/LastAdded.csproj` — SDK-style, `<UseWPF>true</UseWPF>` |
| Build script | `build.ps1` — PowerShell 5.1+; verifies .NET 10 SDK (installs via winget if missing), then runs `dotnet publish --configuration Release --runtime win-x64 -p:PublishSingleFile=true` |
| Output | `LastAdded/bin/Release/net10.0-windows/win-x64/publish/LastAdded.exe` (framework-dependent single-file; requires .NET 10 Desktop Runtime on target) |
| Package manager | NuGet (implicit via SDK — no explicit packages) |
