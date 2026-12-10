namespace LastAdded;

public class SeriesEntry
{
    private readonly List<FileEntry> _entries = [];

    public SeriesEntry(string name)
    {
        Name = name;
    }

    public string Name { get; }

    public void RegisterEntry(FileEntry entry)
    {
        _entries.Add(entry);
    }

    public IReadOnlyList<FileEntry> Entries => _entries;
}
