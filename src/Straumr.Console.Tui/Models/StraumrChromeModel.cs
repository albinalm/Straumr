namespace Straumr.Console.Tui.Models;

public sealed record StraumrChromeModel
{
    public required StraumrLayoutKind Layout { get; init; }

    public required StraumrMotionModel Motion { get; init; }
}
