# Recent TV Series File Finder

A Windows desktop app that shows your newest TV episodes first.

## What is it?

Recent TV Series File Finder scans the storage folders you choose and lists the most recently added video files, grouped by series and season. Instead of browsing a media library folder by folder, you see what arrived lately and open it with a double-click. The interface is available in English (default), German and French, with a light or dark theme.

## Features

- See the newest episodes first, sorted by the date they were added.
- Combine several storage folders in one list.
- Narrow the list to a single series, then clear the filter to see everything again.
- Open an episode in your default player with a double-click or Enter.
- Reveal an episode in Windows Explorer from the right-click menu.
- Keep track of how many times you watched each episode.
- Choose the interface language and a light or dark theme in **File ▸ Settings…**.
- Move your watch list to another PC with export and import.
- Keep view counters working when your library sits on read-only storage such as a network share.

## Screenshot

<img src="docs/images/screenshot.png" alt="Application screenshot showing the episodes list.">

## Requirements

- Windows
- [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)

## Quick Start

Download the latest version from the [Releases page](https://github.com/Mistralys/recent-files-finder/releases), unpack it and start the app. It is fully portable, no installation needed.

On the first start, the **Folders…** dialog opens by itself. Add the folder that holds your series (laid out as `{Series}/{Season}/file`), confirm with OK, and the episode list fills in behind a loading indicator.

## Learn More

| Resource | Description |
|----------|-------------|
| [User Guide](docs/user-guide.md) | Storage folders, supported file types, view counters, and moving your watch list to another PC. |
| [Releases](https://github.com/Mistralys/recent-files-finder/releases) | Downloadable ZIP archives with built binaries for each version. |
| [Changelog](changelog.md) | What changed in each version. |

## **License**

[MIT License](/LICENSE)

## Like it? A tea is appreciated!

<a href="https://buymeacoffee.com/aeonoftime"><img src="docs/images/buy-me-a-tea.png" alt="Buy me a tea" width="200"></a>

## Credits

I created this for my own use, and decided to share it with the community.

I developed this originally by hand, and recently improved it with agentic coding using the agent personas from my [AI Insights](https://github.com/Mistralys/ai-insights) project. If you are interested in the development process, the folder [docs/agents/implementation-history](./docs/agents/implementation-history) contains the individual agent plans used to incrementally develop the application.

> NOTE: My guidance, the use of personas and detailed implementation plans guarantee that this is not a vibe-coded application.
