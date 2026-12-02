using Straumr.Console.Tui.Screens.Components.Shared;
using XenoAtom.Terminal.UI;
using XenoAtom.Terminal.UI.Controls;

namespace Straumr.Console.Tui.Helpers;

internal static class EditorChromeHelpers
{
    public static PagedPane Pages(PagedPanePageModel[] pages) => new(!StraumrStyleService.IsModern, pages);

    public static Visual Classic(Visual header, Visual bar, Visual tabRule, Visual pane, Visual footer) =>
        new Grid()
            .Columns(new ColumnDefinition { Width = GridLength.Star() })
            .Rows(
                new RowDefinition { Height = GridLength.Auto }, new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto }, new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Star() }, new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto })
            .Cell(header, 0, 0)
            .Cell(StraumrSurfaceHelpers.HeaderDivider(), 1, 0)
            .Cell(bar, 2, 0)
            .Cell(tabRule, 3, 0)
            .Cell(pane, 4, 0)
            .Cell(StraumrSurfaceHelpers.FooterDivider(), 5, 0)
            .Cell(footer, 6, 0)
            .HorizontalAlignment(Align.Stretch)
            .VerticalAlignment(Align.Stretch);

    public static Visual Modern(PanelModel panel, Visual footer) =>
        new Grid()
            .Columns(new ColumnDefinition { Width = GridLength.Star() })
            .Rows(new RowDefinition { Height = GridLength.Star() }, new RowDefinition { Height = GridLength.Auto })
            .Cell(new PanelBox(null, panel).Root, 0, 0)
            .Cell(footer, 1, 0)
            .HorizontalAlignment(Align.Stretch)
            .VerticalAlignment(Align.Stretch);
}
