using Straumr.Console.Tui.Screens.Components.Request;

namespace Straumr.Console.Tui.Helpers;

internal static class ResponsePresenterHelpers
{
    public static IResponsePresenter Create(Func<ClassicResponsePresenter> classic, Func<InlineResponsePresenter> inline) =>
        StraumrStyleService.IsModern ? inline() : classic();
}
