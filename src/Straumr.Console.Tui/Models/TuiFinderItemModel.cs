namespace Straumr.Console.Tui.Models;

public sealed record TuiFinderItemModel(TuiScreen Screen, Guid Id, string Name, string? Meta);
