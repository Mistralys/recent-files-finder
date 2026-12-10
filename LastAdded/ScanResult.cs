namespace LastAdded;

/// <summary>Outcome of scanning the configured folders.</summary>
public record ScanResult(
    List<MetadataStore> Stores,
    List<FileEntry> Entries,
    List<SeriesEntry> Series,
    List<string> MissingFolders);
