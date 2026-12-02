using Straumr.Core.Enums;
using Straumr.Core.Models;
using XenoAtom.Terminal.UI;

namespace Straumr.Console.Tui.Services;

internal sealed class SendProgressTracker(Func<Visual> anchor) : IProgress<StraumrSendProgress>
{
    private StraumrSendProgress? _latest;

    public event Action<StraumrSendProgress?>? Changed;

    public void Reset()
    {
        Volatile.Write(ref _latest, null);
        Changed?.Invoke(null);
    }

    public void Report(StraumrSendProgress value)
    {
        StraumrSendProgress? previous = Interlocked.Exchange(ref _latest, value);
        if (previous is not null && previous.Phase == value.Phase && previous.Name == value.Name)
        {
            return;
        }

        if (anchor().App is { } app)
        {
            app.Post(() => Changed?.Invoke(value));
        }
    }

    public string Label() => Volatile.Read(ref _latest) switch
    {
        { Phase: StraumrSendPhase.ResolvingVariable, Name: { } name } => $"resolving {SecretFormatting.Display(name)}",
        { Phase: StraumrSendPhase.FetchingToken, Name: { } name } => $"fetching token {SecretFormatting.Display(name)}",
        { Phase: StraumrSendPhase.ReceivingBody, ContentLength: > 0 and var length } progress =>
            $"↓ {ContentFormatting.Size(progress.Bytes)} of {ContentFormatting.Size(length)}",
        { Phase: StraumrSendPhase.ReceivingBody } progress => $"↓ {ContentFormatting.Size(progress.Bytes)}",
        _ => "sending"
    };
}
