# AGENTS.md — LastAdded (Recent TV Series File Finder)

> **This is the operating manual for AI agents entering this codebase.**
> Read this file first. Follow it precisely.

---

## 1. Project Manifest — Start Here!

**Location:** `docs/agents/project-manifest/`

The Project Manifest is the **canonical source of truth**. Read it before touching any source file.

| Document | Description |
|---|---|
| [README.md](docs/agents/project-manifest/README.md) | Manifest index and project overview. |
| [tech-stack.md](docs/agents/project-manifest/tech-stack.md) | Runtime, frameworks, build tools, and architectural patterns. |
| [file-tree.md](docs/agents/project-manifest/file-tree.md) | Annotated directory structure of the project. |
| [api-surface.md](docs/agents/project-manifest/api-surface.md) | Public constructors, properties, and method signatures for all classes. |
| [data-flows.md](docs/agents/project-manifest/data-flows.md) | Main interaction paths through the application. |
| [constraints.md](docs/agents/project-manifest/constraints.md) | Established rules, conventions, and non-obvious gotchas. |

### Quick Start Workflow

1. **Read** `README.md` — understand what the project is and what the manifest contains.
2. **Read** `tech-stack.md` — know the runtime (.NET 10 / WPF), language (C# latest), and architecture (single-window code-behind, no MVVM).
3. **Read** `constraints.md` — internalize hard limits (1000-file cap, French UI, `Series/` directory convention, single-file code organization).
4. **Reference** `api-surface.md` and `data-flows.md` as needed during implementation.
5. **Check** `file-tree.md` before searching for any file.

---

## 2. Manifest Maintenance Rules

When you make a code change, you **must** update the corresponding manifest documents.

| Change Made | Documents to Update |
|---|---|
| New class, property, or method added | `api-surface.md` |
| Class renamed or removed | `api-surface.md`, `data-flows.md` |
| New file or directory created | `file-tree.md` |
| Directory restructured or files moved | `file-tree.md` |
| Dependency or NuGet package added/removed | `tech-stack.md` |
| Target framework changed | `tech-stack.md`, `constraints.md` |
| Build script modified | `tech-stack.md` |
| UI interaction flow added or changed | `data-flows.md` |
| Hard-coded limit changed (e.g., file cap) | `constraints.md` |
| Naming convention or coding pattern changed | `constraints.md` |
| Architecture changed (e.g., MVVM introduced) | `tech-stack.md`, `constraints.md`, `api-surface.md` |
| Implementation plan completed | Add synthesis to `docs/agents/implementation-history/` |

---

## 3. Efficiency Rules — Search Smart

Do **not** scan source files when the answer is already in the manifest.

- **Finding files?** → Check `file-tree.md` FIRST.
- **Understanding classes or methods?** → Check `api-surface.md` FIRST.
- **Implementation patterns or frameworks?** → Check `tech-stack.md` FIRST.
- **Interaction flows or data paths?** → Check `data-flows.md` FIRST.
- **Limits, conventions, or gotchas?** → Check `constraints.md` FIRST.
- **Only then** open source files (`MainWindow.xaml.cs`, `MainWindow.xaml`, etc.).

This is a small, single-file application. All logic lives in `LastAdded/MainWindow.xaml.cs`. Do not waste tokens searching for code elsewhere.

---

## 4. Failure Protocol & Decision Matrix

| Scenario | Action | Priority |
|---|---|---|
| Ambiguous requirement | Use most restrictive interpretation. | MUST |
| Manifest/code conflict | Trust manifest, flag code for fix. | MUST |
| Missing documentation | Flag gap, do not invent facts. | MUST |
| Untested code path | Proceed with caution, add test recommendation. | SHOULD |
| `Series/` folder not found at runtime | Application silently falls back to the base directory (binary is placed above or inside `Series/`) — this is by design. | INFO |
| Episode regex doesn't match | Defaults to `S00E00` — this is by design, do not treat as a bug. | INFO |
| UI text appears in French | This is intentional. Do not translate to English unless explicitly asked. | MUST |
| Single-file organization feels wrong | This is the established architecture. Do not refactor into multiple files unless explicitly instructed. | MUST |
| No unit tests exist | Flag coverage gaps in recommendations, but do not block work. | SHOULD |

---

## 5. Project Stats

| Item | Value |
|---|---|
| **Language** | C# (latest) |
| **Runtime** | .NET 10 (`net10.0-windows`) |
| **UI Framework** | WPF (Windows Presentation Foundation) |
| **Architecture** | Single-window code-behind (no MVVM) |
| **Package Manager** | NuGet (implicit via SDK — no external packages) |
| **Test Framework** | None |
| **Build Tool** | `dotnet build` via `build.ps1` (PowerShell 5.1+) |
| **Build Command** | `.\build.ps1` (or `dotnet build --configuration Release`) |
| **Build Output** | `LastAdded/bin/Release/net10.0-windows/` |
| **Solution File** | `LastAdded.sln` |
| **Source Files** | `LastAdded/MainWindow.xaml` + `LastAdded/MainWindow.xaml.cs` (all logic) |
