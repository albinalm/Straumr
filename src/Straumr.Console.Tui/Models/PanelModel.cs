using XenoAtom.Terminal.UI;
using XenoAtom.Terminal.UI.Controls;

namespace Straumr.Console.Tui.Models;

internal sealed record PanelModel(Visual Content, Visual Title)
{
    public Func<string?>? TopRight { get; init; }
    public Func<Visual?>? TopRightVisual { get; init; }
    public Func<Visual?>? BottomLeft { get; init; }
    public Func<Visual?>? BottomRight { get; init; }
    public GridLength Height { get; init; } = GridLength.Star();
    public Func<Visual>? FocusTarget { get; init; }
    public int? Number { get; init; }
}
