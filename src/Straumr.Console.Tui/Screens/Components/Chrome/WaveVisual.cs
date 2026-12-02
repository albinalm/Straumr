using System.Diagnostics;
using System.Text;
using XenoAtom.Terminal.UI;
using XenoAtom.Terminal.UI.Animation;
using XenoAtom.Terminal.UI.Geometry;
using XenoAtom.Terminal.UI.Layout;
using XenoAtom.Terminal.UI.Rendering;
using XenoAtom.Terminal.UI.Styling;

namespace Straumr.Console.Tui.Screens.Components.Chrome;

internal sealed class WaveVisual : Visual, IAnimatedVisual
{
    private const string Levels = "▁▂▃▄▅▆▇█";
    private static readonly long FrameTicks = Stopwatch.Frequency / 15;
    private readonly int _height;
    private readonly long _started = Stopwatch.GetTimestamp();
    private readonly int _width;
    private long _next;

    public WaveVisual(int width, int height)
    {
        _width = width;
        _height = height;
        HorizontalAlignment = Align.Center;
    }

    public long NextAnimationTick => StraumrStyleService.Motion.Pulse ? _next : long.MaxValue;

    public bool AdvanceAnimation(long timestamp)
    {
        if (!StraumrStyleService.Motion.Pulse || timestamp < _next)
        {
            return false;
        }

        _next = timestamp + FrameTicks;
        return true;
    }

    protected override SizeHints MeasureCore(in LayoutConstraints constraints)
    {
        int width = constraints.IsWidthBounded ? Math.Min(_width, Math.Max(0, constraints.MaxWidth)) : _width;
        return SizeHints.Fixed(new Size(width, _height));
    }

    protected override void RenderOverride(CellBuffer buffer)
    {
        Rectangle bounds = Bounds;
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        double time = StraumrStyleService.Motion.Pulse ? (double)(Stopwatch.GetTimestamp() - _started) / Stopwatch.Frequency : 0;
        int eighths = bounds.Height * Levels.Length;
        bool blends = StraumrStyleService.Accent.IsRgbLike && StraumrStyleService.Background.IsRgbLike;
        TextStyle shade = blends ? TextStyle.None : TextStyle.Dim;
        for (int x = 0; x < bounds.Width; x++)
        {
            double crest = Crest(x, bounds.Width, time);
            int level = Math.Max(1, (int)Math.Round(crest * eighths));
            Color color = StraumrStyleService.Blend(StraumrStyleService.Accent, StraumrStyleService.Background, 0.3 + 0.18 * (1 - crest));
            for (int row = 0; row < bounds.Height; row++)
            {
                int fill = Math.Clamp(level - (bounds.Height - 1 - row) * Levels.Length, 0, Levels.Length);
                if (fill > 0)
                {
                    buffer.SetCell(bounds.X + x, bounds.Y + row, new Rune(Levels[fill - 1]), ChromeDrawing.Ink(color, shade));
                }
            }
        }
    }

    private static double Crest(int x, int width, double time)
    {
        double along = width <= 1 ? 0.5 : (double)x / (width - 1);
        double envelope = Math.Pow(Math.Sin(Math.PI * along), 0.7);
        double swell = Math.Sin(2 * Math.PI * x / 22.0 - time * 2.4);
        double ripple = Math.Sin(2 * Math.PI * x / 9.0 + time * 1.5);
        return Math.Clamp(envelope * (0.55 + 0.3 * swell + 0.15 * ripple), 0, 1);
    }
}
