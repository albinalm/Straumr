using Straumr.Console.Tui.Screens.Components.Shared;
using XenoAtom.Terminal.UI;
using XenoAtom.Terminal.UI.Geometry;
using XenoAtom.Terminal.UI.Layout;

namespace Straumr.Console.Tui.Screens.Components.Chrome;

internal sealed class ResponsivePanels : Visual
{
    public const int WideColumns = 100;
    public const int StackedColumns = 60;
    public const int RoomyRows = 30;
    private const int Gap = 1;
    private readonly Visual _detail;
    private readonly Func<bool> _full;
    private readonly Visual _list;
    private readonly Func<bool> _showList;
    private readonly PaneSplits _splits;
    private PanelArrangement _arrangement = PanelArrangement.Wide;
    private bool _roomy = true;

    public ResponsivePanels(Visual list, Visual detail, PaneSplits splits, Func<bool> full, Func<bool> showList,
        State<PanelArrangement> arrangement, State<bool> roomy)
    {
        (_list, _detail, _splits, _full, _showList) = (list, detail, splits, full, showList);
        (Arrangement, Roomy) = (arrangement, roomy);
        (_arrangement, _roomy) = (arrangement.Value, roomy.Value);
        AttachChild(list);
        AttachChild(detail);
        HorizontalAlignment = Align.Stretch;
        VerticalAlignment = Align.Stretch;
    }

    public State<PanelArrangement> Arrangement { get; }

    public State<bool> Roomy { get; }

    protected override int ChildrenCount => 2;

    protected override Visual GetChild(int index) => index switch
    {
        0 => _list,
        1 => _detail,
        _ => throw new ArgumentOutOfRangeException(nameof(index))
    };

    protected override SizeHints MeasureCore(in LayoutConstraints constraints)
    {
        int width = constraints.MaxWidth == LayoutConstraints.Unbounded.MaxWidth
            ? Math.Max(1, constraints.MinWidth)
            : Math.Max(1, constraints.MaxWidth);
        int height = constraints.MaxHeight == LayoutConstraints.Unbounded.MaxHeight
            ? Math.Max(1, constraints.MinHeight)
            : Math.Max(1, constraints.MaxHeight);
        Publish(width, App?.Terminal.Size.Rows ?? height);
        (Rectangle list, Rectangle detail) = Split(new Rectangle(0, 0, width, height));
        _list.Measure(new LayoutConstraints(list.Width, list.Width, list.Height, list.Height));
        _detail.Measure(new LayoutConstraints(detail.Width, detail.Width, detail.Height, detail.Height));
        return SizeHints.Flex(
            new Size(1, 1),
            new Size(width, height),
            new Size(LayoutConstraints.Unbounded.MaxWidth, LayoutConstraints.Unbounded.MaxHeight),
            1,
            1,
            1,
            1);
    }

    protected override void ArrangeCore(in Rectangle finalRect)
    {
        (Rectangle list, Rectangle detail) = Split(finalRect);
        _list.Arrange(list);
        _detail.Arrange(detail);
    }

    private void Publish(int columns, int rows)
    {
        PanelArrangement arrangement = columns >= WideColumns ? PanelArrangement.Wide
            : columns >= StackedColumns ? PanelArrangement.Stacked
            : PanelArrangement.Single;
        if (arrangement != _arrangement)
        {
            _arrangement = arrangement;
            Arrangement.Value = arrangement;
        }

        bool roomy = rows >= RoomyRows;
        if (roomy != _roomy)
        {
            _roomy = roomy;
            Roomy.Value = roomy;
        }
    }

    private (Rectangle List, Rectangle Detail) Split(Rectangle area)
    {
        int share = _splits.Panels.TrackedShare;
        bool full = _full();
        switch (_arrangement)
        {
            case PanelArrangement.Single:
                return _showList()
                    ? (area, new Rectangle(area.X, area.Y, 0, 0))
                    : (new Rectangle(area.X, area.Y, 0, 0), area);
            case PanelArrangement.Stacked:
                {
                    int top = full ? 0 : area.Height * share / 100;
                    return (new Rectangle(area.X, area.Y, area.Width, top),
                        new Rectangle(area.X, area.Y + top, area.Width, area.Height - top));
                }
            default:
                {
                    int left = full ? 0 : Math.Max(0, area.Width - Gap) * share / 100;
                    int offset = full ? 0 : left + Gap;
                    return (new Rectangle(area.X, area.Y, left, area.Height),
                        new Rectangle(area.X + offset, area.Y, Math.Max(0, area.Width - offset), area.Height));
                }
        }
    }
}
