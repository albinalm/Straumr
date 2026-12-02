using XenoAtom.Terminal;
using XenoAtom.Terminal.UI;
using XenoAtom.Terminal.UI.Controls;
using XenoAtom.Terminal.UI.Geometry;

namespace Straumr.Console.Tui.Screens.Components.Chrome;

internal sealed class PanelBox
{
    private static readonly Thickness ContentInset = new(1, 0, 1, 0);
    private readonly PanelModel _model;

    public PanelBox(int? number, PanelModel model, Func<int>? total = null)
    {
        _model = model;
        Number = number;
        Group group = new Group()
            .Padding(ContentInset)
            .Content(model.Content)
            .HorizontalAlignment(Align.Stretch)
            .VerticalAlignment(Align.Stretch);
        group.SetStyle(StraumrStyleService.Panel);
        group.TopLeftText(Title(number, model.Title, group, total));
        if (model.TopRight is { } topRight)
        {
            TextBlock label = new TextBlock(() => topRight() ?? string.Empty).Style(StraumrStyleService.MutedText);
            group.TopRightText(() => topRight() is null ? null : label);
        }

        if (model.TopRightVisual is { } topRightVisual)
        {
            group.TopRightText(topRightVisual);
        }

        if (model.BottomLeft is { } bottomLeft)
        {
            group.BottomLeftText(bottomLeft);
        }

        if (model.BottomRight is { } bottomRight)
        {
            group.BottomRightText(bottomRight);
        }

        group.PointerPressed((_, e) =>
        {
            if (e.Button == TerminalMouseButton.Left && !model.Content.Owns() && Focus())
            {
                e.Handled = true;
            }
        });
        Root = group;
    }

    public Group Root { get; }

    public Visual Content => _model.Content;

    public GridLength Height => _model.Height;

    public int? Number { get; }

    public bool Focus()
    {
        if (_model.FocusTarget?.Invoke() is { App: { } app } target && target.IsReachable() && target.IsVisible)
        {
            app.Focus(target);
            return true;
        }

        return _model.Content.FocusInto();
    }

    private static Visual Title(int? number, Visual title, Group group, Func<int>? total) =>
        number is { } index
            ? new HStack(
                    new TextBlock(() => total?.Invoke() is > 0 and var count ? $"[{index}/{count}]" : $"[{index}]").Style(() => group.HasFocusWithin ? StraumrStyleService.AccentText : StraumrStyleService.MutedText),
                    title)
                .Spacing(1)
            : title;
}
