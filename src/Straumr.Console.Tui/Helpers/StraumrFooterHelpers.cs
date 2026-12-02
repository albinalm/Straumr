using Straumr.Console.Tui.Screens.Components.Shared;
using XenoAtom.Terminal.UI;
using XenoAtom.Terminal.UI.Controls;
using XenoAtom.Terminal.UI.Styling;

namespace Straumr.Console.Tui.Helpers;

internal static class StraumrFooterHelpers
{

    public static Visual Create(
        Func<string?> workspace,
        Func<string?> notice,
        Func<TextBlockStyle> noticeStyle,
        Visual? prompt = null,
        Func<bool>? promptOpen = null,
        Func<IEnumerable<MenuItem>>? screenMenu = null)
    {
        Func<bool> open = promptOpen ?? (() => false);
        Visual noticeText = new TextBlock(() => notice() ?? string.Empty)
            .Style(noticeStyle)
            .Trimming(TextTrimming.EndEllipsis)
            .HorizontalAlignment(Align.Stretch);

        return StraumrStyleService.IsModern
            ? Modern(workspace, notice, noticeStyle, noticeText, prompt, open, screenMenu)
            : Classic(notice, noticeText, prompt, open);
    }

    private static Visual Classic(Func<string?> notice, Visual noticeText, Visual? prompt, Func<bool> open)
    {
        ZStack classic = new ZStack(
                StraumrSurfaceHelpers.Inset(new HintBar().Style(StraumrStyleService.CommandBar), StraumrSurfaceHelpers.RowInset)
                    .IsVisible(() => !open() && notice() is null),
                StraumrSurfaceHelpers.Inset(noticeText, StraumrSurfaceHelpers.RowInset)
                    .IsVisible(() => !open() && notice() is not null))
            .HorizontalAlignment(Align.Stretch);
        if (prompt is not null)
        {
            classic.Add(prompt);
        }

        return classic;
    }

    private static Visual Modern(
        Func<string?> workspace,
        Func<string?> notice,
        Func<TextBlockStyle> noticeStyle,
        Visual noticeText,
        Visual? prompt,
        Func<bool> open,
        Func<IEnumerable<MenuItem>>? screenMenu)
    {
        Visual left = screenMenu is null
            ? Workspace(workspace)
            : new HStack(StraumrHeaderHelpers.MenuButton(screenMenu, true), Workspace(workspace)).Spacing(2);
        Visual toast = new HStack(
                new PulseDot(noticeStyle, notice),
                noticeText)
            .Spacing(1)
            .HorizontalAlignment(Align.Stretch);

        Visual right = new ZStack(
                new HintBar().Style(StraumrStyleService.CommandBar).IsVisible(() => notice() is null),
                toast.IsVisible(() => notice() is not null))
            .HorizontalAlignment(Align.Stretch);

        Visual status = new Grid()
            .Columns(
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = GridLength.Star() })
            .Rows(new RowDefinition { Height = GridLength.Auto })
            .ColumnGap(3)
            .Cell(left, 0, 0)
            .Cell(right, 0, 1)
            .HorizontalAlignment(Align.Stretch);

        ZStack modern = new ZStack(
                StraumrSurfaceHelpers.Inset(status, StraumrSurfaceHelpers.RowInset).IsVisible(() => !open()))
            .HorizontalAlignment(Align.Stretch);
        if (prompt is not null)
        {
            modern.Add(prompt);
        }

        return modern;
    }

    private static Visual Workspace(Func<string?> workspace) =>
        new HStack(
                new TextBlock(() => workspace() is null ? "no workspace" : "workspace").Style(StraumrStyleService.MutedText),
                new TextBlock(() => workspace() ?? string.Empty)
                    .Style(() => StraumrStyleService.GreenText with { TextStyle = TextStyle.Bold })
                    .Trimming(TextTrimming.EndEllipsis)
                    .IsVisible(() => workspace() is not null))
            .Spacing(1);
}
