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

    private const int FooterRows = 8;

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
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Star() })
            .Cell(filter.Root.MaxHeight(() => filter.IsEditing ? int.MaxValue : 0), 0, 0)
            .Cell(new ComputedVisual(() => content())
                .HorizontalAlignment(Align.Stretch)
                .VerticalAlignment(Align.Stretch), 1, 0)
            .HorizontalAlignment(Align.Stretch)
            .VerticalAlignment(Align.Stretch);

        return new PanelModel(body, Title(title))
        {
            TopRight = count,
            BottomLeft = () => filter.Text.Length == 0 || filter.IsEditing ? null : query
        };
    }

    public static Visual Detail(Func<Visual?> head, Visual body, bool fill = true)
    {
        Padder none = new Padder().Padding(new Thickness(0));
        Padder? wrapper = null;

        Visual Wrap()
        {
            if (head() is not { } visual)
            {
                return none;
            }

            if (wrapper?.Content == visual)
            {
                return wrapper;
            }

            wrapper = new Padder(visual).Padding(new Thickness(0, 0, 0, 1)).HorizontalAlignment(Align.Stretch);
            return wrapper;
        }

        return new Grid()
            .Columns(new ColumnDefinition { Width = GridLength.Star() })
            .Rows(
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = fill ? GridLength.Star() : GridLength.Auto })
            .Cell(new ComputedVisual(Wrap).HorizontalAlignment(Align.Stretch), 0, 0)
            .Cell(body, 1, 0)
            .HorizontalAlignment(Align.Stretch)
            .VerticalAlignment(Align.Stretch);
    }

    public static Visual Loading(Visual content, Func<bool> covered) =>
        new ZStack(
                new Padder(content).Padding(new Thickness(0)).HorizontalAlignment(Align.Stretch).VerticalAlignment(Align.Stretch)
                    .IsVisible(() => !covered()),
                ResourceScreenLayoutHelpers.Message(new HStack(
                        new Spinner().Style(StraumrStyleService.BusySpinner),
                        new TextBlock("loading").Style(StraumrStyleService.MutedText))
                    .Spacing(1)).IsVisible(covered))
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
        Func<int> total = () => 0;
        int[] numbers = Numbers([list, .. detail, .. listFooter is null ? (PanelModel[])[] : [listFooter]]);
        var listBox = new PanelBox(numbers[0], list, () => total());
        PanelBox[] details = detail.Select((panel, index) => new PanelBox(numbers[index + 1], panel, () => total())).ToArray();
        PanelBox? footerBox = listFooter is null ? null : new PanelBox(numbers[^1], listFooter, () => total());
        var emptyBox = new PanelBox(details.Length == 0 ? 2 : details.Min(box => box.Number), empty, () => total());
        var arrangement = new State<PanelArrangement>(PanelArrangement.Wide);
        var roomy = new State<bool>(true);
        bool listLast = true;
        int detailLast = 0;

        bool FooterShown() => footerBox is not null && roomy.Value && arrangement.Value != PanelArrangement.Stacked;

        bool ShowList()
        {
            if (listBox.Root.HasFocusWithin || footerBox?.Root.HasFocusWithin == true)
            {
                listLast = true;
            }
            else if (emptyBox.Root.HasFocusWithin || details.Any(box => box.Root.HasFocusWithin))
            {
                listLast = false;
            }

            return listLast;
        }

        int FocusedDetail()
        {
            int index = Array.FindIndex(details, box => box.Root.HasFocusWithin);
            detailLast = index >= 0 ? index : detailLast;
            return detailLast;
        }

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

        Visual stack = Stack(splits, details, Active, () => arrangement.Value == PanelArrangement.Single, FocusedDetail);
        Visual detailColumn = new FlexiblePane(new ComputedVisual(() => hasDetail() ? stack : emptyBox.Root)
            .HorizontalAlignment(Align.Stretch)
            .VerticalAlignment(Align.Stretch));

        Visual listColumn = footerBox is null
            ? new FlexiblePane(listBox.Root)
            : new PanelStack([new FlexiblePane(listBox.Root), footerBox.Root.IsVisible(FooterShown)],
                index => index == 0 ? GridLength.Star() : GridLength.Fixed(FooterShown() ? FooterRows : 0));

        var layout = new ResponsivePanels(listColumn, detailColumn, splits, Full, ShowList, arrangement, roomy);

        IReadOnlyList<PanelBox> Panels()
        {
            PanelBox[] shown = hasDetail() ? [listBox, .. details] : [listBox, emptyBox];
            return (FooterShown() ? [.. shown, footerBox!] : shown).OrderBy(box => box.Number).ToList();
        }

        total = () => arrangement.Value == PanelArrangement.Single ? Panels().Max(box => box.Number ?? 0) : 0;

        filter.AttachCommands(listBox.Root);
        AttachResizeCommands(layout, splits, filter, detailColumn);
        AttachFocusCommands(layout, Panels, () => zoom.Value = ZoomModel.None);
        AttachZoomCommand(layout, zoom, details, hasDetail);
        return layout;
    }

    public static void AttachFocusCommands(Visual layout, Func<IReadOnlyList<PanelBox>> panels, Action? unzoom = null)
    {
        for (int number = 1; number <= PanelCount; number++)
        {
            int panel = number;
            string id = $"Straumr.FocusPanel{number}";
            layout.AddCommand(new Command
            {
                Id = id,
                LabelMarkup = $"Panel {number}",
                Gesture = TuiKeybindHelpers.Get(id),
                Importance = CommandImportance.Tertiary,
                Presentation = CommandPresentation.None,
                CanExecute = _ => StraumrStyleService.IsModern && !layout.IsTyping() && Panel(panels(), panel) is not null,
                IsVisible = _ => StraumrStyleService.IsModern && !layout.IsTyping() && Panel(panels(), panel) is not null,
                ConsumesGestureWhenUnavailable = false,
                Execute = _ =>
                {
                    unzoom?.Invoke();
                    Panel(panels(), panel)?.Focus();
                }
            });
        }

        foreach ((string id, string label, int step) in ((string, string, int)[])
                 [("Straumr.NextPane", "Next pane", 1), ("Straumr.PreviousPane", "Previous pane", -1)])
        {
            foreach (string commandId in (string[])[id, id + "Alternate"])
            {
                layout.AddCommand(new Command
                {
                    Id = commandId,
                    LabelMarkup = label,
                    Gesture = TuiKeybindHelpers.Get(commandId),
                    Importance = CommandImportance.Secondary,
                    Presentation = commandId == id ? CommandPresentation.CommandBar : TuiKeybindHelpers.SecondaryPresentation(id),
                    CanExecute = _ => StraumrStyleService.IsModern && !layout.IsTyping(),
                    IsVisible = _ => StraumrStyleService.IsModern && !layout.IsTyping(),
                    ConsumesGestureWhenUnavailable = false,
                    Execute = _ => StepPanel(panels(), step, unzoom)
                });
            }
        }
    }

    private static PanelBox? Panel(IReadOnlyList<PanelBox> panels, int number) =>
        panels.FirstOrDefault(box => box.Number == number);

    private static int[] Numbers(IReadOnlyList<PanelModel> panels)
    {
        int[] ranked = Enumerable.Range(0, panels.Count).OrderBy(index => panels[index].Number ?? index + 1).ToArray();
        int[] numbers = new int[panels.Count];
        for (int rank = 0; rank < ranked.Length; rank++)
        {
            numbers[ranked[rank]] = rank + 1;
        }

        return numbers;
    }

    private static void StepPanel(IReadOnlyList<PanelBox> panels, int step, Action? unzoom)
    {
        int current = panels.ToList().FindIndex(panel => panel.Root.Owns());
        for (int offset = 1; offset <= panels.Count; offset++)
        {
            int index = current < 0
                ? step > 0 ? offset - 1 : panels.Count - offset
                : ((current + step * offset) % panels.Count + panels.Count) % panels.Count;
            if (index == current)
            {
                return;
            }

            unzoom?.Invoke();
            if (panels[index].Focus())
            {
                return;
            }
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

    private static Visual Stack(PaneSplits splits, PanelBox[] panels, Func<ZoomModel> zoom, Func<bool> single, Func<int> focused)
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

        GridLength Height(int index) => single()
            ? index == focused() ? GridLength.Star() : GridLength.Fixed(0)
            : zoom() switch
        {
            { Level: PanelZoomLevel.Normal } => Normal(index),
            { Level: PanelZoomLevel.Half, Panel: var panel } => index == panel ? GridLength.Star(HalfShare) : GridLength.Star(1),
            { Panel: var panel } => index == panel ? GridLength.Star() : GridLength.Fixed(0)
        };

        return new PanelStack(panels.Select(panel => panel.Root).ToArray(), Height);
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
