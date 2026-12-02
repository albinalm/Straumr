using XenoAtom.Terminal.UI;
using XenoAtom.Terminal.UI.Controls;
using XenoAtom.Terminal.UI.Geometry;
using XenoAtom.Terminal.UI.Layout;

namespace Straumr.Console.Tui.Screens.Components.Chrome;

internal sealed class PanelStack : Visual
{
    private readonly Func<int, GridLength> _height;
    private readonly Visual[] _panels;

    public PanelStack(Visual[] panels, Func<int, GridLength> height)
    {
        (_panels, _height) = (panels, height);
        foreach (Visual panel in panels)
        {
            AttachChild(panel);
        }

        HorizontalAlignment = Align.Stretch;
        VerticalAlignment = Align.Stretch;
    }

    protected override int ChildrenCount => _panels.Length;

    protected override Visual GetChild(int index) => _panels[index];

    protected override SizeHints MeasureCore(in LayoutConstraints constraints)
    {
        int width = constraints.MaxWidth == LayoutConstraints.Unbounded.MaxWidth
            ? Math.Max(1, constraints.MinWidth)
            : Math.Max(1, constraints.MaxWidth);
        int height = constraints.MaxHeight == LayoutConstraints.Unbounded.MaxHeight
            ? Math.Max(1, constraints.MinHeight)
            : Math.Max(1, constraints.MaxHeight);
        int[] rows = Rows(height);
        for (int index = 0; index < _panels.Length; index++)
        {
            _panels[index].Measure(new LayoutConstraints(width, width, rows[index], rows[index]));
        }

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
        int[] rows = Rows(finalRect.Height);
        int y = finalRect.Y;
        for (int index = 0; index < _panels.Length; index++)
        {
            _panels[index].Arrange(new Rectangle(finalRect.X, y, finalRect.Width, rows[index]));
            y += rows[index];
        }
    }

    private int[] Rows(int total)
    {
        GridLength[] lengths = Enumerable.Range(0, _panels.Length).Select(_height).ToArray();
        int[] rows = new int[lengths.Length];
        int remaining = total;
        double weight = 0;
        for (int index = 0; index < lengths.Length; index++)
        {
            if (lengths[index].Type == GridUnitType.Fixed)
            {
                rows[index] = Math.Clamp((int)lengths[index].Value, 0, remaining);
                remaining -= rows[index];
            }
            else
            {
                weight += Math.Max(0, lengths[index].Value);
            }
        }

        int last = Array.FindLastIndex(lengths, length => length.Type != GridUnitType.Fixed && length.Value > 0);
        int left = remaining;
        for (int index = 0; index < lengths.Length && weight > 0; index++)
        {
            if (lengths[index].Type == GridUnitType.Fixed || lengths[index].Value <= 0)
            {
                continue;
            }

            rows[index] = index == last ? left : (int)(remaining * lengths[index].Value / weight);
            left -= rows[index];
        }

        return rows;
    }
}
