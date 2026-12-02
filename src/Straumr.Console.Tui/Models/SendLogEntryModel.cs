namespace Straumr.Console.Tui.Models;

public sealed record SendLogEntryModel(long Key, DateTimeOffset Started, long StartedTimestamp, SendLogKind Kind, Guid Workspace, Guid Id, string Name, string? Method)
{
    public bool InFlight { get; init; } = true;
    public int? Status { get; init; }
    public bool Failed { get; init; }
    public string? Note { get; init; }
    public TimeSpan? Duration { get; init; }
    public DateTimeOffset? Sent { get; init; }
    public string? Fingerprint { get; init; }
}
