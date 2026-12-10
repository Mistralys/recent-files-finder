namespace LastAdded;

/// <summary>Result of a file action; the caller decides how to present a failure.</summary>
/// <param name="Status">What happened.</param>
/// <param name="Detail">Technical detail for a failure (for example an exception message), if any.</param>
public record FileActionResult(FileActionStatus Status, string? Detail = null)
{
    public bool Succeeded => Status == FileActionStatus.Success;
}
