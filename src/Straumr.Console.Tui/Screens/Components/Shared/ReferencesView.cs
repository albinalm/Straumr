using XenoAtom.Terminal.UI;
using XenoAtom.Terminal.UI.Controls;

namespace Straumr.Console.Tui.Screens.Components.Shared;

internal sealed class ReferencesView
{
    private readonly ResourceList _list;
    private readonly State<string> _message = new("Unavailable.");
    private ReferenceModel[] _references = [];
    private string? _resolving;
    public ReferencesView(Action<ReferenceModel> activate)
    {
        _list = new ResourceList([], new TextBlock(() => _message.Value)
            .Style(StraumrStyleService.MutedText).Wrap(true), "Go to");
        _list.ItemActivated += index => activate(_references[index]);
        Root = ResourceScreenLayoutHelpers.Scrollable(_list);
    }
    public Visual Root { get; }
    public Visual FocusTarget => _list;
    public void SetReferences(IReadOnlyList<ReferenceModel> references, bool resetSelection = false)
    {
        ReferenceModel? selected = !resetSelection && (uint)_list.SelectedIndex < (uint)_references.Length
            ? _references[_list.SelectedIndex] : null;
        _references = references.OrderBy(reference => reference.IsSecret)
            .ThenBy(reference => reference.Name, StringComparer.OrdinalIgnoreCase).ToArray();
        _message.Value = "No variable or secret references.";
        SetRows();
        int index = selected is null ? -1 : Array.FindIndex(_references, reference =>
            reference.IsSecret == selected.IsSecret && reference.Name.Equals(selected.Name, StringComparison.Ordinal));
        _list.SelectedIndex = index >= 0 ? index : 0;
    }
    public void SetResolving(string? name)
    {
        if (_resolving == name)
        {
            return;
        }

        _resolving = name;
        int selected = _list.SelectedIndex;
        SetRows();
        _list.SelectedIndex = selected;
    }

    private void SetRows() =>
        _list.SetRows(_references.Select(reference => new ResourceRowModel(reference.Name,
            $"{(reference.IsSecret ? "secret" : "variable")} · {(reference.Available ? "available" : "unavailable")}",
            IsBroken: !reference.Available,
            InFlight: !reference.IsSecret && reference.Name.Equals(_resolving, StringComparison.OrdinalIgnoreCase))));

    public void SetMessage(string message)
    {
        _message.Value = message;
        _list.SetRows([]);
    }
}
