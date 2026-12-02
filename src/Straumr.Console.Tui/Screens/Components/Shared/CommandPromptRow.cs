using XenoAtom.Terminal.UI;
using XenoAtom.Terminal.UI.Geometry;
using XenoAtom.Terminal.UI.Input;
using XenoAtom.Terminal.UI.Layout;

namespace Straumr.Console.Tui.Screens.Components.Shared;

internal sealed class CommandPromptRow : Visual, IModalVisual
{
    private readonly Visual _close;
    private readonly Visual _editor;
    private readonly Visual _list;

    public CommandPromptRow(Visual editor, Visual close, Visual list)
    {
        _editor = editor;
        _close = close;
        _list = list;
        AttachChild(list);
        AttachChild(editor);
        AttachChild(close);
        HorizontalAlignment = Align.Stretch;
    }

    protected override int ChildrenCount => 3;

    public bool IsModal => IsVisible;

    protected override Visual GetChild(int index) => index switch
    {
        0 => _list,
        1 => _editor,
        _ => _close
    };

    protected override SizeHints MeasureCore(in LayoutConstraints constraints)
    {
        _close.Measure(constraints);
        int closeWidth = _close.DesiredSize.Width;

        int available = constraints.IsWidthBounded
            ? Math.Max(0, constraints.MaxWidth - closeWidth)
            : LayoutConstraints.Unbounded.MaxWidth;
        _editor.Measure(new LayoutConstraints(0, available, 1, 1));

        int listHeight = 0;
        if (_list.IsVisible)
        {
            int width = constraints.IsWidthBounded ? constraints.MaxWidth : LayoutConstraints.Unbounded.MaxWidth;
            _list.Measure(new LayoutConstraints(0, width, 0, LayoutConstraints.Unbounded.MaxHeight));
            listHeight = _list.DesiredSize.Height;
        }

        Size size = constraints.Clamp(
            new Size(_editor.DesiredSize.Width + closeWidth, 1 + listHeight));

        return SizeHints.Flex(new Size(closeWidth, size.Height), size, size, 1, 0, 1, 0);
    }

    protected override void ArrangeCore(in Rectangle finalRect)
    {
        int listHeight = _list.IsVisible ? Math.Max(0, finalRect.Height - 1) : 0;
        _list.Arrange(new Rectangle(finalRect.X, finalRect.Y, finalRect.Width, listHeight));

        int y = finalRect.Y + listHeight;
        int height = Math.Min(1, finalRect.Height);
        int closeWidth = Math.Min(finalRect.Width, _close.DesiredSize.Width);

        _close.Arrange(new Rectangle(
            finalRect.Right - closeWidth, y, closeWidth, height));
        _editor.Arrange(new Rectangle(
            finalRect.X, y,
            Math.Max(0, finalRect.Width - closeWidth), height));
    }
}
