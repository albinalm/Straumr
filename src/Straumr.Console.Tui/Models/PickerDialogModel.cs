namespace Straumr.Console.Tui.Models;

internal sealed record PickerDialogModel(string Title, string? Prompt, string Placeholder, string EmptyMessage, string ConfirmLabel)
{
    public int Width { get; init; } = 72;

    public int MaxHeight { get; init; } = 12;
}
