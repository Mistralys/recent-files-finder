namespace LastAdded;

/// <summary>Outcome category of a file action such as opening a file or revealing it in Explorer.</summary>
public enum FileActionStatus
{
    Success,
    NoAssociatedApplication,
    FileNotFound,
    ExplorerUnavailable
}
