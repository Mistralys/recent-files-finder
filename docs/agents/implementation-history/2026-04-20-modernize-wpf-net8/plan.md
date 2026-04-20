# Plan: Modernize WPF Application to .NET 8 / SDK-style Project


## Summary
Migrate the "LastAdded" WPF application from the legacy .NET Framework 4.8 / old-style `.csproj` to .NET 8 with an SDK-style project file, modern C# language features, a unified namespace, and the required runtime behavioural fixes. The application is a small media-file browser with two DataGrids (file list + series filter) and code-behind logic — no NuGet dependencies or complex infrastructure.


## Architectural Context
- **Solution file:** `LastAdded.sln`
- **Project file:** `WpfApp1\LastAdded.csproj` — legacy verbose MSBuild format targeting `net4.8`.
- **Source files:**
  - `WpfApp1\App.xaml` / `WpfApp1\App.xaml.cs` — application entry point, namespace `WpfApp1`.
  - `WpfApp1\MainWindow.xaml` / `WpfApp1\MainWindow.xaml.cs` — single window with two DataGrids, all logic in code-behind. Contains model classes `FileEntry` and `SeriesEntry` inline. Namespace `WpfApp1`.
- **Boilerplate / legacy files:**
  - `WpfApp1\Properties\AssemblyInfo.cs`
  - `WpfApp1\Properties\Resources.Designer.cs` / `Resources.resx`
  - `WpfApp1\Properties\Settings.Designer.cs` / `Settings.settings`
  - `WpfApp1\App.config`
- **Icon:** `WpfApp1\Arrioch-Senary-Drive-Drive-Windows.ico`
- **Root namespace declared in csproj:** `LastAdded` — but all source files use namespace `WpfApp1` (mismatch).
- **No NuGet package references.** No unit tests. No MVVM framework.


## Approach / Architecture
1. **Replace the project file** with a minimal SDK-style `.csproj` targeting `net8.0-windows` with `<UseWPF>true</UseWPF>`.
2. **Clean stale build artifacts** — delete `bin\` and `obj\` to prevent conflicts between old-style and SDK-style MSBuild outputs.
3. **Delete legacy boilerplate** that the SDK auto-generates (`AssemblyInfo.cs`, `Resources.Designer.cs`, `Settings.Designer.cs`, `App.config`).
4. **Unify the namespace** to `LastAdded` across all source files and XAML `x:Class` / `xmlns:local` declarations.
5. **Fix the `Process.Start` breaking change** — .NET 8 requires `UseShellExecute = true` to open files.
6. **Apply modern C# 12 idioms** — file-scoped namespaces, nullable reference types (with all required fixes), auto-properties, source-generated regex, primary constructor simplification where appropriate.
7. **Verify the solution file** — confirm it loads correctly (no modifications needed since the project path is unchanged).


## Rationale
- SDK-style projects are the standard for all new .NET work; they eliminate hundreds of lines of boilerplate, enable `dotnet` CLI tooling, and are required for .NET 8.
- .NET 8 is the latest LTS release, giving long-term support and access to modern C# and runtime improvements.
- Fixing the namespace mismatch now avoids confusion in every future change.
- The app is small enough that a direct migration is low-risk; no phased approach is needed.
- MVVM adoption is intentionally **out of scope** — it is an architectural redesign, not a modernisation prerequisite.


## Detailed Steps

### Step 1 — Replace the project file
Replace the contents of `WpfApp1\LastAdded.csproj` with a minimal SDK-style project:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net8.0-windows</TargetFramework>
    <RootNamespace>LastAdded</RootNamespace>
    <AssemblyName>LastAdded</AssemblyName>
    <UseWPF>true</UseWPF>
    <ApplicationIcon>Arrioch-Senary-Drive-Drive-Windows.ico</ApplicationIcon>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

### Step 2 — Clean stale build artifacts
Delete the `WpfApp1\bin\` and `WpfApp1\obj\` directories. Stale MSBuild artifacts (e.g., `App.g.cs`, `.lref` files) from the old-style project format will cause confusing build failures with the new SDK-style project file.

### Step 3 — Delete legacy boilerplate files
Remove the following files (no longer needed with SDK-style projects):
- `WpfApp1\Properties\AssemblyInfo.cs`
- `WpfApp1\Properties\Resources.Designer.cs`
- `WpfApp1\Properties\Resources.resx`
- `WpfApp1\Properties\Settings.Designer.cs`
- `WpfApp1\Properties\Settings.settings`
- `WpfApp1\App.config`

If the `Properties` folder is empty after deletion, remove it as well.

### Step 4 — Unify namespace to `LastAdded`
In **`WpfApp1\App.xaml`**:
- Change `x:Class="WpfApp1.App"` → `x:Class="LastAdded.App"`
- Change `xmlns:local="clr-namespace:WpfApp1"` → `xmlns:local="clr-namespace:LastAdded"`

In **`WpfApp1\App.xaml.cs`**:
- Change `namespace WpfApp1` → `namespace LastAdded;` (file-scoped)

In **`WpfApp1\MainWindow.xaml`**:
- Change `x:Class="WpfApp1.MainWindow"` → `x:Class="LastAdded.MainWindow"`
- Change `xmlns:local="clr-namespace:WpfApp1"` → `xmlns:local="clr-namespace:LastAdded"`

In **`WpfApp1\MainWindow.xaml.cs`**:
- Change `namespace WpfApp1` → `namespace LastAdded;` (file-scoped)

### Step 5 — Fix `Process.Start` breaking change
In `WpfApp1\MainWindow.xaml.cs`, in the `FileEntry.Open()` method, replace:
```csharp
System.Diagnostics.Process.Start(FullPath);
```
with:
```csharp
System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(FullPath)
{
    UseShellExecute = true
});
```

### Step 6 — Modernize C# code
Apply across `MainWindow.xaml.cs` and `App.xaml.cs`:
- **File-scoped namespaces** (already covered in Step 4).
- **Remove unnecessary `using` directives** — `ImplicitUsings` covers `System`, `System.Collections.Generic`, `System.Linq`, `System.IO`, etc.
- **Auto-properties**: simplify `SeriesEntry.Name`, `SeriesEntry.Entries`, and all `FileEntry` backing-field properties to auto-properties or `{ get; }` with constructor init.
- **Nullable annotations and required fixes** — enabling `<Nullable>enable</Nullable>` will produce warnings that must be resolved:
  - `Directory.GetParent(folder)` in `FileEntry.Parse()` returns `DirectoryInfo?` — add a null check or `!` assertion before accessing `.Name`.
  - `string resultString = null;` — change to `string? resultString = null;`.
  - `FilesList.SelectedItem as FileEntry` in `FilesList_MouseDoubleClick` returns `FileEntry?` — add a null guard before calling `.Open()`.
  - `SeriesList.SelectedItem` in the filter predicate — already guarded by `!= null`, but the cast `(SeriesEntry)SeriesList.SelectedItem` should use a null-safe pattern.
  - Annotate `string?` on fields/properties where null is a valid state.
- **Replace `Convert.ToInt16`** with `int.Parse` (the values are used as `int` anyway).
- **Use `is` pattern** instead of `== ""` / `== null` checks where appropriate.
- **Source-generated regex** — replace the two `new Regex(...)` allocations in `FileEntry.Parse()` with `[GeneratedRegex]` partial methods. These are currently instantiated on every `FileEntry` construction (up to 1000 times). .NET 8 supports compile-time source-generated regex via `[GeneratedRegex("pattern", RegexOptions.IgnoreCase)]` on a `static partial` method, eliminating repeated runtime compilation.

### Step 7 — Verify the solution file
Open `LastAdded.sln` and confirm it loads the migrated project correctly. The project path (`WpfApp1\LastAdded.csproj`) is unchanged and the `.sln` uses the standard C# project type GUID `{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}`, which is valid for SDK-style projects — **no `.sln` modifications are required**. Note: the `.sln` header still says `# Visual Studio 15` / `VisualStudioVersion = 15.0.27004.2002`; VS 2022 will auto-update these markers on first open.

### Step 8 — Build and verify
Build the solution and fix any remaining compilation errors. Verify the application launches and both DataGrids populate correctly.


## Dependencies
- .NET 8 SDK must be installed on the build machine.
- Visual Studio 2022 17.8+ (for .NET 8 WPF designer support).


## Required Components
- `WpfApp1\LastAdded.csproj` (modified — replaced with SDK-style)
- `WpfApp1\App.xaml` (modified — namespace)
- `WpfApp1\App.xaml.cs` (modified — namespace, modernize)
- `WpfApp1\MainWindow.xaml` (modified — namespace)
- `WpfApp1\MainWindow.xaml.cs` (modified — namespace, Process.Start fix, modernize C#)
- `LastAdded.sln` (verified — no changes needed)
- `WpfApp1\Properties\AssemblyInfo.cs` (deleted)
- `WpfApp1\Properties\Resources.Designer.cs` (deleted)
- `WpfApp1\Properties\Resources.resx` (deleted)
- `WpfApp1\Properties\Settings.Designer.cs` (deleted)
- `WpfApp1\Properties\Settings.settings` (deleted)
- `WpfApp1\App.config` (deleted)


## Assumptions
- The `Properties\Resources.resx` and `Settings.settings` files are not actively referenced by application code (confirmed: no references found in source).
- The `.ico` file remains in the same relative location inside the project folder.
- .NET 8 SDK is available in the development environment.


## Constraints
- Must remain a single-project WPF desktop application.
- No NuGet packages are to be introduced in this migration (keeping the zero-dependency footprint).
- The folder name `WpfApp1\` is kept as-is to avoid solution-wide path changes; renaming the folder is out of scope.


## Out of Scope
- MVVM refactoring (architectural redesign, not a modernization prerequisite).
- Renaming the `WpfApp1\` project folder to `LastAdded\`.
- Adding unit tests.
- UI/UX redesign.
- Localization.
- Git operations (branching, committing).


## Acceptance Criteria
- The project file is SDK-style and targets `net8.0-windows`.
- All legacy boilerplate files (`AssemblyInfo.cs`, `Resources.Designer.cs`, `Settings.Designer.cs`, `App.config`) are removed.
- All source files use the unified `LastAdded` namespace with file-scoped namespace syntax.
- `Process.Start` uses `UseShellExecute = true`.
- Modern C# 12 idioms are applied (auto-properties, nullable annotations, `int.Parse`, pattern matching, source-generated regex).
- All nullable reference type warnings are resolved (not suppressed).
- The solution builds with zero errors and zero warnings.
- The application launches and both DataGrids display data correctly.


## Testing Strategy
- **Build verification:** `dotnet build` succeeds with no errors or warnings.
- **Smoke test:** Launch the application manually; confirm the file list DataGrid populates from the configured directory and the series filter DataGrid filters correctly.
- **Double-click test:** Double-click a file entry to verify `Process.Start` with `UseShellExecute = true` opens the file.
- **Filter test:** Select a series in the right grid, confirm the left grid filters; click the "X" button, confirm the filter clears.


## Risks & Mitigations
| Risk | Mitigation |
|------|------------|
| **`Process.Start` breaks file opening at runtime** | Explicitly set `UseShellExecute = true`; smoke-test double-click behaviour. |
| **SDK-style project picks up unintended files via globbing** | Verify the build output contains only expected assemblies; add `<EnableDefaultNoneItems>false</EnableDefaultNoneItems>` if stray files appear. |
| **Designer support gaps in VS for .NET 8 WPF** | Requires VS 2022 17.8+; fallback to XAML-only editing if designer is unstable. |
| **Nullable reference type warnings after enabling NRT** | Plan includes explicit fixes for all known nullable sites (`Directory.GetParent`, `SelectedItem` casts, `string?` fields). Build must pass with zero warnings. |
| **Stale `obj/bin` artifacts cause build failures after csproj replacement** | Step 2 deletes `bin\` and `obj\` before the first SDK-style build. |
| **Hardcoded directory path in `MainWindow.xaml.cs` may not exist on dev machine** | This is pre-existing; out of scope but noted. Smoke test will reveal immediately. |
