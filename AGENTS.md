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
| [architecture-notes.md](docs/agents/project-manifest/architecture-notes.md) | Cross-boundary contracts (metadata JSON format, file naming, settings file), design rationale, and runtime substrate. |
| [data-flows.md](docs/agents/project-manifest/data-flows.md) | Main interaction paths through the application. |
| [constraints.md](docs/agents/project-manifest/constraints.md) | Established rules, conventions, and non-obvious gotchas. |
| [curation-log.md](docs/agents/project-manifest/curation-log.md) | Standing decisions about the manifest's shape, plus the history of verification passes. |

Agent-facing history outside the manifest: [docs/agents/implementation-history/](docs/agents/implementation-history/) holds one synthesis per completed implementation plan, supplementing `constraints.md` with the reasoning behind past changes.

### Quick Start Workflow

1. **Read** `README.md` — understand what the project is and what the manifest contains.
2. **Read** `tech-stack.md` — runtime, language, and architecture.
3. **Read** `constraints.md` — hard limits, conventions, and gotchas.
4. **Reference** `architecture-notes.md` and `data-flows.md` as needed during implementation.
5. **Check** `file-tree.md` before searching for any file.
6. **Consult** `curation-log.md` when a gap or oddity in the manifest looks deliberate.

---

## 2. Manifest Maintenance Rules

When you make a code change, you **must** update the corresponding manifest documents.

| Change Made | Documents to Update |
|---|---|
| New class, property, or method added | No manifest update; the manifest holds no signature inventory. |
| Cross-boundary contract or design rationale changed | `architecture-notes.md` |
| Class renamed or removed | `data-flows.md` and `file-tree.md`, wherever they name it |
| New file or directory created | `file-tree.md` |
| Directory restructured or files moved | `file-tree.md` |
| Dependency or NuGet package added/removed | `tech-stack.md` |
| Target framework changed | `tech-stack.md`, `constraints.md` |
| Build script modified | `tech-stack.md` |
| UI interaction flow added or changed | `data-flows.md` |
| Hard-coded limit changed (e.g., file cap) | `constraints.md` |
| Naming convention or coding pattern changed | `constraints.md` |
| Architecture changed (e.g., MVVM introduced) | `tech-stack.md`, `constraints.md`, `architecture-notes.md` |
| Implementation plan completed | Add synthesis to `docs/agents/implementation-history/` |

---

## 3. Efficiency Rules — Search Smart

Do **not** scan source files when the answer is already in the manifest.

- **Finding files?** → Check `file-tree.md` FIRST.
- **Signatures of classes or methods?** → Read the source file's own comments.
- **Cross-boundary contracts or design rationale?** → Check `architecture-notes.md` FIRST.
- **Implementation patterns or frameworks?** → Check `tech-stack.md` FIRST.
- **Interaction flows or data paths?** → Check `data-flows.md` FIRST.
- **Limits, conventions, or gotchas?** → Check `constraints.md` FIRST.
- **Only then** open source files, located through `file-tree.md`.

---

## 4. Failure Protocol & Decision Matrix

| Scenario | Action | Priority |
|---|---|---|
| Ambiguous requirement | Use most restrictive interpretation. | MUST |
| Manifest/code conflict | Trust manifest, flag code for fix. | MUST |
| Missing documentation | Flag gap, do not invent facts. | MUST |
| Untested code path | Proceed with caution, add test recommendation. | SHOULD |
| Behaviour looks like a bug but `constraints.md` or `data-flows.md` documents it | Treat it as by design; do not fix it unless explicitly asked. | MUST |
| UI text language differs from the conversation language | Keep the existing UI language per `constraints.md`; do not translate unless explicitly asked. | MUST |
| Code organization feels wrong | Follow the Code Organization rules in `constraints.md`. Do not refactor unless explicitly instructed. | MUST |
| Changed code has no tests | Flag the coverage gap in recommendations, but do not block work. | SHOULD |

---

## 5. Project Stats

| Item | Value |
|---|---|
| **Language** | C# (latest) |
| **Runtime** | .NET 10 (`net10.0-windows`) |
| **UI Framework** | WPF (Windows Presentation Foundation) |
| **Architecture** | Code-behind, two windows (no MVVM) |
| **Package Manager** | NuGet (implicit via SDK — no external packages) |
| **Test Framework** | None |
| **Build Tool** | `dotnet publish` via `build.ps1` (PowerShell 5.1+) |
| **Build Command** | `.\build.ps1` |
| **Build Output** | `LastAdded/bin/Release/net10.0-windows/win-x64/publish/LastAdded.exe` |
| **Solution File** | `LastAdded.sln` |
