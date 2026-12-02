using Straumr.Console.Tui.Screens.Components.Shared;
using XenoAtom.Terminal.UI;
using XenoAtom.Terminal.UI.Commands;
using XenoAtom.Terminal.UI.Controls;
using XenoAtom.Terminal.UI.Geometry;

namespace Straumr.Console.Tui.Helpers;

internal static class ModernPanelHelpers
{
    public const int PanelCount = 4;

    public const string ZoomCommandId = "Straumr.Zoom";

    private const int HalfShare = 3;

    private const int CollapsedRows = 2;

    private const int FooterRows = 8;

    private const int FooterMinimumRows = 30;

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
        params PanelModel[] detail) =>
        Screen(new State<ZoomModel>(ZoomModel.None), list, filter, splits, hasDetail, empty, detail);

    public static Visual Screen(
        State<ZoomModel> zoom,
        PanelModel list,
        ResourceFilter filter,
        PaneSplits splits,
        Func<bool> hasDetail,
        PanelModel empty,
        params PanelModel[] detail) =>
        Screen(zoom, list, null, filter, splits, hasDetail, empty, detail);

    public static Visual Screen(
        State<ZoomModel> zoom,
        PanelModel list,
        PanelModel? listFooter,
        ResourceFilter filter,
        PaneSplits splits,
        Func<bool> hasDetail,
        PanelModel empty,
        params PanelModel[] detail)
    {
        var listBox = new PanelBox(1, list);
        PanelBox[] details = detail.Select((panel, index) => new PanelBox(index + 2, panel)).ToArray();
        PanelBox? footerBox = listFooter is null ? null : new PanelBox(details.Length + 2, listFooter);
        var emptyBox = new PanelBox(2, empty);
        Grid layout = null!;

        bool FooterShown() => footerBox is not null && TerminalViewportHelpers.Rows(layout) >= FooterMinimumRows;

        ZoomModel Active()
        {
            ZoomModel value = zoom.Value;
            bool elsewhere = listBox.Root.HasFocusWithin || footerBox?.Root.HasFocusWithin == true ||
                             details.Where((_, index) => index != value.Panel).Any(box => box.Root.HasFocusWithin);
            return value.Level == PanelZoomLevel.Normal || value.Panel >= details.Length || elsewhere || !hasDetail()
                ? ZoomModel.None
                : value;
        }

        bool Full() => Active().Level == PanelZoomLevel.Full;

        Visual stack = Stack(splits, details, Active);
        Visual detailColumn = new FlexiblePane(new ComputedVisual(() => hasDetail() ? stack : emptyBox.Root)
            .HorizontalAlignment(Align.Stretch)
            .VerticalAlignment(Align.Stretch));

        Visual listColumn = footerBox is null
            ? new FlexiblePane(listBox.Root)
            : new Grid()
                .Columns(new ColumnDefinition { Width = GridLength.Star() })
                .Rows(
                    new RowDefinition { Height = GridLength.Star() },
                    new RowDefinition().Height(() => FooterShown() ? GridLength.Fixed(FooterRows) : GridLength.Fixed(0)))
                .Cell(new FlexiblePane(listBox.Root), 0, 0)
                .Cell(footerBox.Root.IsVisible(FooterShown), 1, 0)
                .HorizontalAlignment(Align.Stretch)
                .VerticalAlignment(Align.Stretch);

        layout = new Grid()
            .Columns(
                new ColumnDefinition().Width(() => Full() ? GridLength.Fixed(0) : splits.Panels.First),
                new ColumnDefinition().Width(() => Full() ? GridLength.Fixed(0) : GridLength.Fixed(1)),
                new ColumnDefinition().Width(() => splits.Panels.Second))
            .Rows(new RowDefinition { Height = GridLength.Star() })
            .Cell(listColumn, 0, 0)
            .Cell(detailColumn, 0, 2)
            .HorizontalAlignment(Align.Stretch)
            .VerticalAlignment(Align.Stretch);

        IReadOnlyList<PanelBox> Panels()
        {
            PanelBox[] shown = hasDetail() ? [listBox, .. details] : [listBox, .. details.Select(_ => emptyBox)];
            return FooterShown() ? [.. shown, footerBox!] : shown;
        }

        filter.AttachCommands(layout);
        AttachResizeCommands(layout, splits, filter, detailColumn);
        AttachFocusCommands(layout, Panels, () => zoom.Value = ZoomModel.None);
        AttachZoomCommand(layout, zoom, details, hasDetail);
        return layout;
    }

    public static void AttachFocusCommands(Visual layout, Func<IReadOnlyList<PanelBox>> panels, Action? unzoom = null)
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
                Execute = _ =>
                {
                    unzoom?.Invoke();
                    panels()[index].Focus();
                }
            });
        }
    }

    private static void AttachZoomCommand(Visual layout, State<ZoomModel> zoom, PanelBox[] details, Func<bool> hasDetail)
    {
        int Focused() => hasDetail() ? Array.FindIndex(details, box => box.Root.HasFocusWithin) : -1;

        layout.AddCommand(new Command
        {
            Id = ZoomCommandId,
            LabelMarkup = "Zoom",
            Gesture = TuiKeybindHelpers.Get(ZoomCommandId),
            Importance = CommandImportance.Secondary,
            Presentation = CommandPresentation.CommandBar,
            CanExecute = _ => !layout.IsTyping() && Focused() >= 0,
            IsVisible = _ => !layout.IsTyping() && Focused() >= 0,
            ConsumesGestureWhenUnavailable = false,
            Execute = _ => zoom.Value = zoom.Value.Next(Focused())
        });
    }

    private static Visual Stack(PaneSplits splits, PanelBox[] panels, Func<ZoomModel> zoom)
    {
        if (panels.Length == 1)
        {
            return panels[0].Root;
        }

        bool split = panels.Length == 2 && panels.All(panel => panel.Height.Type == GridUnitType.Star);
        if (split)
        {
            splits.UseStack();
        }

        GridLength Normal(int index) => split ? index == 0 ? splits.Stack.First : splits.Stack.Second : panels[index].Height;

        GridLength Height(int index) => zoom() switch
        {
            { Level: PanelZoomLevel.Normal } => Normal(index),
            { Level: PanelZoomLevel.Half, Panel: var panel } => index == panel ? GridLength.Star(HalfShare) : GridLength.Star(1),
            { Panel: var panel } => index == panel ? GridLength.Star() : GridLength.Fixed(CollapsedRows)
        };

        Grid stack = new Grid()
            .Columns(new ColumnDefinition { Width = GridLength.Star() })
            .Rows(panels.Select((_, index) => new RowDefinition().Height(() => Height(index))).ToArray())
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
