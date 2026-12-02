using Straumr.Core.Models;
using XenoAtom.Terminal.UI;

namespace Straumr.Console.Tui.Screens.Components.Request;

internal sealed class ClassicResponsePresenter(
    Func<string?> workspaceName,
    Func<ResponseBodyOptionsModel> options,
    Action<string, string> openBody,
    Action cancel,
    Func<Guid, bool> resend,
    Action opened,
    Action closed) : IResponsePresenter
{
    private RequestResponseView? _view;

    public bool IsOpen => _view is not null;

    public Visual? Progress => null;

    public bool IsSending(Guid id) => false;

    public void Sending(Guid id, StraumrRequest request, Action restoreFocus)
    {
        _view = Build(id, request, restoreFocus);
        Show();
    }

    public void Open(Guid id, StraumrRequest request, StraumrResponse response, Action restoreFocus)
    {
        _view = Build(id, request, restoreFocus);
        _view.Complete(response, true);
        Show();
    }

    public void Complete(StraumrResponse response) => _view?.Complete(response);

    public void Fail(string summary, string? detail = null) => _view?.Fail(summary, detail);

    public void Update() => _view?.Update();

    public bool Report(string message)
    {
        if (_view is not { } view)
        {
            return false;
        }

        view.Report(message, true);
        return true;
    }

    public void Suspend() => _view?.Suspend();

    private RequestResponseView Build(Guid id, StraumrRequest request, Action restoreFocus) =>
        new(request, workspaceName(), options, openBody, cancel, () =>
        {
            if (resend(id))
            {
                _view?.Restart();
            }
        }, () =>
        {
            _view = null;
            restoreFocus();
            closed();
        });

    private void Show()
    {
        _view!.Show();
        opened();
    }
}
