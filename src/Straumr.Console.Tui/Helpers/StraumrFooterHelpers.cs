using Straumr.Console.Tui.Screens.Components.Shared;
using XenoAtom.Terminal.UI;
using XenoAtom.Terminal.UI.Controls;
using XenoAtom.Terminal.UI.Styling;

namespace Straumr.Console.Tui.Helpers;

internal static class StraumrFooterHelpers
{
    private const string Separator = "›";

    public static Visual Create(
        Func<IReadOnlyList<(string Text, TextBlockStyle Style)>> location,
        Func<string?> notice,
        Func<TextBlockStyle> noticeStyle,
        Visual? prompt = null,
        Func<bool>? promptOpen = null)
    {
        Func<bool> open = promptOpen ?? (() => false);
        Visual noticeText = new TextBlock(() => notice() ?? string.Empty)
            .Style(noticeStyle)
            .Trimming(TextTrimming.EndEllipsis)
            .HorizontalAlignment(Align.Stretch);

        return StraumrStyleService.IsModern
            ? Modern(location, notice, noticeStyle, noticeText, prompt, open)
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
        Func<IReadOnlyList<(string Text, TextBlockStyle Style)>> location,
        Func<string?> notice,
        Func<TextBlockStyle> noticeStyle,
        Visual noticeText,
        Visual? prompt,
        Func<bool> open)
    {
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
            .Cell(new ComputedVisual(() => Location(location())), 0, 0)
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

    private static Visual Location(IReadOnlyList<(string Text, TextBlockStyle Style)> parts)
    {
        HStack line = new HStack().Spacing(1);
        for (int index = 0; index < parts.Count; index++)
        {
            if (index > 0)
            {
                line.Add(new TextBlock(Separator).Style(StraumrStyleService.MutedText));
            }

            line.Add(new TextBlock(parts[index].Text).Style(parts[index].Style).Trimming(TextTrimming.EndEllipsis));
        }

        return line;
    }
}
