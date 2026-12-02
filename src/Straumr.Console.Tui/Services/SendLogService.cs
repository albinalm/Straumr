using System.Diagnostics;

namespace Straumr.Console.Tui.Services;

public sealed class SendLogService
{
    public const int Capacity = 200;
    private readonly List<SendLogEntryModel> _entries = [];
    private long _nextKey;

    public int Version { get; private set; }

    public IReadOnlyList<SendLogEntryModel> Entries => _entries;

    public long Begin(SendLogKind kind, Guid workspace, Guid id, string name, string? method = null)
    {
        long key = ++_nextKey;
        _entries.Insert(0, new SendLogEntryModel(key, DateTimeOffset.Now, Stopwatch.GetTimestamp(), kind, workspace, id, name, method));
        if (_entries.Count > Capacity)
        {
            _entries.RemoveAt(_entries.Count - 1);
        }

        Version++;
        return key;
    }

    public void Complete(long key, int? status = null, bool failed = false, string? note = null, TimeSpan? duration = null,
        DateTimeOffset? sent = null, string? fingerprint = null)
    {
        int index = _entries.FindIndex(entry => entry.Key == key);
        if (index < 0)
        {
            return;
        }

        SendLogEntryModel entry = _entries[index];
        _entries[index] = entry with
        {
            InFlight = false,
            Status = status,
            Failed = failed,
            Note = note,
            Duration = duration ?? Stopwatch.GetElapsedTime(entry.StartedTimestamp),
            Sent = sent,
            Fingerprint = fingerprint
        };
        Version++;
    }
}
