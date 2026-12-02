using Straumr.Core.Models;
using System.Diagnostics;
using XenoAtom.Terminal.UI;

namespace Straumr.Console.Tui.Screens.Components.Request;

internal sealed class InlineResponsePresenter : IResponsePresenter
{
    private readonly Stopwatch _clock = new();
    private readonly Action _changed;
    private readonly Action _focusResponse;
    private readonly Action<string> _failed;
    private readonly State<Guid?> _sending = new(null);

    public InlineResponsePresenter(Action<string> failed, Action focusResponse, Action changed, Func<string> label)
    {
        _failed = failed;
        _focusResponse = focusResponse;
        _changed = changed;
        Progress = InFlightPulseHelpers.Modern(label, _clock);
    }

    public bool IsOpen => false;

    public Visual? Progress { get; }

    public bool IsSending(Guid id) => _sending.Value == id;

    public void Sending(Guid id, StraumrRequest request, Action restoreFocus)
    {
        _sending.Value = id;
        _clock.Restart();
        _changed();
    }

    public void Open(Guid id, StraumrRequest request, StraumrResponse response, Action restoreFocus) => _focusResponse();

    public void Complete(StraumrResponse response) => Stop();

    public void Fail(string summary, string? detail = null)
    {
        Stop();
        _failed(detail is null ? summary : $"{summary}: {detail}");
    }

    public void Update() { }

    public bool Report(string message) => false;

    public void Suspend() { }

    private void Stop()
    {
        _clock.Stop();
        _sending.Value = null;
        _changed();
    }
}
