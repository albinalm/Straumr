using XenoAtom.Terminal.UI;
using XenoAtom.Terminal.UI.Commands;

namespace Straumr.Console.Tui.Screens.Components.Shared;

internal static class KeysPopup
{
    public const string CommandId = "Straumr.Shortcuts";

    private const string GlobalTag = "global";

    public static PickerDialog<KeysPopupEntryModel> Create(TerminalApp app, Visual focus)
    {
        IReadOnlyList<KeysPopupEntryModel> entries = Collect(app, focus);
        return new PickerDialog<KeysPopupEntryModel>(
            new PickerDialogModel("Keys", null, "filter keys", "No keys match this filter.", "Run") { MaxHeight = 18 },
            query => Rows(entries, query.Trim()),
            entry => app.Post(() =>
            {
                app.Focus(focus);
                if (entry.Command.CanExecuteFor(entry.Target))
                {
                    entry.Command.Execute(entry.Target);
                }
            }));
    }

    private static IEnumerable<(KeysPopupEntryModel Item, ResourceRowModel Row)> Rows(
        IReadOnlyList<KeysPopupEntryModel> entries, string query) =>
        entries
            .Select(entry => (Entry: entry, Rank: FuzzyMatchHelpers.RankFields(query, entry.Label, entry.Key)))
            .Where(match => match.Rank != FuzzyMatchHelpers.NoMatch)
            .OrderBy(match => match.Rank)
            .Select(match => (match.Entry, new ResourceRowModel(match.Entry.Label,
                LeadingToken: new ResourceTokenModel(match.Entry.Key, StraumrStyleService.AccentText),
                TrailingToken: match.Entry.IsGlobal ? new ResourceTokenModel(GlobalTag, StraumrStyleService.MutedText) : null)));

    private static List<KeysPopupEntryModel> Collect(TerminalApp app, Visual focus)
    {
        List<KeysPopupEntryModel> local = [];
        List<KeysPopupEntryModel> global = [];
        HashSet<string> seen = new(StringComparer.Ordinal) { CommandId };
        for (Visual? visual = focus; visual is not null; visual = visual.Parent)
        {
            Append(local, visual, visual.Commands, seen, false);
        }

        Append(global, focus, app.GlobalCommands, seen, true);
        return [.. local.OrderBy(entry => entry.Command.Importance), .. global.OrderBy(entry => entry.Command.Importance)];
    }

    private static void Append(List<KeysPopupEntryModel> destination, Visual target, IReadOnlyList<Command> commands,
        HashSet<string> seen, bool isGlobal)
    {
        foreach (Command command in commands)
        {
            if (command.Id.EndsWith(".Shifted", StringComparison.Ordinal) || command.Id.EndsWith(".Letter", StringComparison.Ordinal))
            {
                continue;
            }

            string key = command.Sequence?.ToString() ?? (command.Gesture is { } gesture ? TuiKeybindHelpers.Text(gesture) : string.Empty);
            if (key.Length == 0 || !command.IsVisibleFor(target) || !command.CanExecuteFor(target) || !seen.Add(command.Id))
            {
                continue;
            }

            destination.Add(new KeysPopupEntryModel(command, target, key, MarkupFormatting.Plain(command.LabelMarkup), isGlobal));
        }
    }
}
