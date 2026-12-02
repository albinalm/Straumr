using Straumr.Core.Models;
using XenoAtom.Terminal.UI;

namespace Straumr.Console.Tui.Screens.Components.Request;

internal interface IResponsePresenter
{
    bool IsOpen { get; }
    Visual? Progress { get; }
    bool IsSending(Guid id);
    void Sending(Guid id, StraumrRequest request, Action restoreFocus);
    void Open(Guid id, StraumrRequest request, StraumrResponse response, Action restoreFocus);
    void Complete(StraumrResponse response);
    void Fail(string summary, string? detail = null);
    void Update();
    bool Report(string message);
    void Suspend();
}
