using Straumr.Console.Tui.Screens.Components.Shared;
using XenoAtom.Terminal.UI;
using XenoAtom.Terminal.UI.Commands;
using XenoAtom.Terminal.UI.Controls;
using XenoAtom.Terminal.UI.Geometry;

namespace Straumr.Console.Tui.Helpers;

internal static class ModernPanelHelpers
{
    public const int PanelCount = 4;

    public static Visual Title(string text) => new TextBlock(text).Style(StraumrStyleService.BrightText);

    public static Visual Title(Visual tabs, string? text = null) =>
        text is null
            ? tabs
            : new HStack(Title(text), new TextBlock("─").Style(StraumrStyleService.MutedText), tabs).Spacing(1);

    public static PanelModel List(string title, Func<string> count, ResourceFilter filter, Func<Visual> content)
    {
        TextBlock query = new TextBlock(() => $"/{filter.Text}").Style(StraumrStyleService.AccentText);
        Visual body = new Grid()
            .Columns(new ColumnDefinition { Width = GridLength.Star() })
            .Rows(
                new RowDefinition().Height(() => filter.Root.Owns() || filter.Text.Length > 0 ? GridLength.Auto : GridLength.Fixed(0)),
                new RowDefinition { Height = GridLength.Star() })
            .Cell(filter.Root, 0, 0)
            .Cell(new ComputedVisual(() => content())
                .HorizontalAlignment(Align.Stretch)
                .VerticalAlignment(Align.Stretch), 1, 0)
            .HorizontalAlignment(Align.Stretch)
            .VerticalAlignment(Align.Stretch);

        return new PanelModel(body, Title(title))
        {
            TopRight = count,
            BottomLeft = () => filter.Text.Length == 0 || filter.Root.Owns() ? null : query
        };
    }

    public static Visual Detail(Func<Visual?> head, Visual body, bool fill = true) =>
        new Grid()
            .Columns(new ColumnDefinition { Width = GridLength.Star() })
            .Rows(
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = fill ? GridLength.Star() : GridLength.Auto })
            .Cell(new ComputedVisual(() => head() is { } visual
                    ? new Padder(visual).Padding(new Thickness(0, 0, 0, 1)).HorizontalAlignment(Align.Stretch)
                    : new Padder().Padding(new Thickness(0)))
                .HorizontalAlignment(Align.Stretch), 0, 0)
            .Cell(body, 1, 0)
            .HorizontalAlignment(Align.Stretch)
            .VerticalAlignment(Align.Stretch);

    public static Func<string?> ShortId(Func<Guid?> id) => () => id()?.ToString()[..8];

    public static PanelModel Empty(Func<string> message) =>
        new(ResourceScreenLayoutHelpers.Message(new TextBlock(message).Style(StraumrStyleService.MutedText)
            .Wrap(true).Trimming(TextTrimming.EndEllipsis)), Title("Details"));

    public static Visual Screen(
        PanelModel list,
        ResourceFilter filter,
        PaneSplits splits,
        Func<bool> hasDetail,
        PanelModel empty,
        params PanelModel[] detail)
    {
        var listBox = new PanelBox(1, list);
        PanelBox[] details = detail.Select((panel, index) => new PanelBox(index + 2, panel)).ToArray();
        var emptyBox = new PanelBox(2, empty);
        Visual stack = Stack(splits, details);
        Visual detailColumn = new FlexiblePane(new ComputedVisual(() => hasDetail() ? stack : emptyBox.Root)
            .HorizontalAlignment(Align.Stretch)
            .VerticalAlignment(Align.Stretch));

        Grid layout = new Grid()
            .Columns(
                splits.Panels.FirstColumn(),
                new ColumnDefinition { Width = GridLength.Fixed(1) },
                splits.Panels.SecondColumn())
            .Rows(new RowDefinition { Height = GridLength.Star() })
            .Cell(new FlexiblePane(listBox.Root), 0, 0)
            .Cell(detailColumn, 0, 2)
            .HorizontalAlignment(Align.Stretch)
            .VerticalAlignment(Align.Stretch);

        filter.AttachCommands(layout);
        AttachResizeCommands(layout, splits, filter, detailColumn);
        AttachFocusCommands(layout, () => hasDetail() ? [listBox, .. details] : [listBox, emptyBox]);
        return layout;
    }

    public static void AttachFocusCommands(Visual layout, Func<IReadOnlyList<PanelBox>> panels)
    {
        for (int number = 1; number <= PanelCount; number++)
        {
            int index = number - 1;
            string id = $"Straumr.FocusPanel{number}";
            layout.AddCommand(new Command
            {
                Id = id,
                LabelMarkup = $"Panel {number}",
                Gesture = TuiKeybindHelpers.Get(id),
                Importance = CommandImportance.Tertiary,
                Presentation = CommandPresentation.None,
                CanExecute = _ => StraumrStyleService.IsModern && !layout.IsTyping() && index < panels().Count,
                IsVisible = _ => StraumrStyleService.IsModern && !layout.IsTyping() && index < panels().Count,
                ConsumesGestureWhenUnavailable = false,
                Execute = _ => panels()[index].Focus()
            });
        }
    }

    private static Visual Stack(PaneSplits splits, PanelBox[] panels)
    {
        if (panels.Length == 1)
        {
            return panels[0].Root;
        }

        RowDefinition[] rows = panels.Select(panel => new RowDefinition { Height = panel.Height }).ToArray();
        if (panels.Length == 2 && panels.All(panel => panel.Height.Type == GridUnitType.Star))
        {
            splits.UseStack();
            rows = [splits.Stack.FirstRow(), splits.Stack.SecondRow()];
        }

        Grid stack = new Grid()
            .Columns(new ColumnDefinition { Width = GridLength.Star() })
            .Rows(rows)
            .HorizontalAlignment(Align.Stretch)
            .VerticalAlignment(Align.Stretch);
        for (int index = 0; index < panels.Length; index++)
        {
            stack.Cell(panels[index].Root, index, 0);
        }

        return stack;
    }

    private static void AttachResizeCommands(Visual layout, PaneSplits splits, ResourceFilter filter, Visual detailColumn)
    {
        bool Editing() => filter.Root.Owns();
        bool Stacked() => splits.HasStack && detailColumn.HasFocusWithin && !Editing();

        layout.AddCommand(ResourceScreenLayoutHelpers.ResizeCommand("Left", () => splits.Panels.Move(-1), () => !Editing() && !Stacked(),
            CommandPresentation.CommandBar, TuiKeybindHelpers.CombinedLabel("Resize", "ResourceScreen.ResizeRight")));
        layout.AddCommand(ResourceScreenLayoutHelpers.ResizeCommand("LeftStacked", () => splits.Panels.Move(-1), Stacked,
            CommandPresentation.CommandBar,
            TuiKeybindHelpers.CombinedLabel("Resize", "ResourceScreen.ResizeDown", "ResourceScreen.ResizeUp", "ResourceScreen.ResizeRight")));
        layout.AddCommand(ResourceScreenLayoutHelpers.ResizeCommand("Right", () => splits.Panels.Move(1), () => !Editing()));
        layout.AddCommand(ResourceScreenLayoutHelpers.ResizeCommand("Up", () => splits.Stack.Move(-1), Stacked));
        layout.AddCommand(ResourceScreenLayoutHelpers.ResizeCommand("Down", () => splits.Stack.Move(1), Stacked));
    }
}
