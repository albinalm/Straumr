namespace Straumr.Console.Tui.Screens.Components.Shared;

internal static class FinderDialog
{
    public const string CommandId = "Straumr.Find";

    private static readonly (TuiScreen Screen, string Token)[] Kinds =
    [
        (TuiScreen.Requests, "rq"),
        (TuiScreen.Auths, "au"),
        (TuiScreen.Variables, "vr"),
        (TuiScreen.Secrets, "sc"),
        (TuiScreen.Workspaces, "ws")
    ];

    public static PickerDialog<TuiFinderItemModel> Create(IReadOnlyList<TuiFinderItemModel> items, Action<TuiFinderItemModel> open) =>
        new(new PickerDialogModel("Find", null, "find by name or URL", "Nothing matches.", "Open") { MaxHeight = 18 },
            query => Rows(items, query.Trim()), open);

    private static IEnumerable<(TuiFinderItemModel Item, ResourceRowModel Row)> Rows(
        IReadOnlyList<TuiFinderItemModel> items, string query) =>
        items
            .Select(item => (Item: item, Rank: FuzzyMatchHelpers.RankFields(query, item.Name, item.Meta)))
            .Where(match => match.Rank != FuzzyMatchHelpers.NoMatch)
            .OrderBy(match => match.Rank)
            .ThenBy(match => Kind(match.Item.Screen))
            .ThenBy(match => match.Item.Name, StringComparer.OrdinalIgnoreCase)
            .Select(match => (match.Item, new ResourceRowModel(SecretFormatting.Display(match.Item.Name), match.Item.Meta,
                LeadingToken: new ResourceTokenModel(Kinds[Kind(match.Item.Screen)].Token, StraumrStyleService.MutedText))));

    private static int Kind(TuiScreen screen) => Array.FindIndex(Kinds, kind => kind.Screen == screen);
}
