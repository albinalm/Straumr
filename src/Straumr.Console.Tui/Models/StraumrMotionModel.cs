namespace Straumr.Console.Tui.Models;

public sealed record StraumrMotionModel(bool Spinner, bool Pulse)
{
    public static StraumrMotionModel All { get; } = new(true, true);

    public static StraumrMotionModel Still { get; } = new(false, false);

    public bool Any => Spinner || Pulse;
}
