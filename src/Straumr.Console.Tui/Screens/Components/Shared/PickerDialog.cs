using XenoAtom.Terminal.UI;
using XenoAtom.Terminal.UI.Controls;

namespace Straumr.Console.Tui.Screens.Components.Shared;

internal sealed class PickerDialog<T>
{
    private readonly Action<T> _choose;
    private readonly Dialog _dialog;
    private readonly ResourceList _list;
    private readonly Func<string, IEnumerable<(T Item, ResourceRowModel Row)>> _rows;
    private List<T> _visible = [];

    public PickerDialog(PickerDialogModel model, Func<string, IEnumerable<(T Item, ResourceRowModel Row)>> rows, Action<T> choose)
    {
        _rows = rows;
        _choose = choose;
        _list = new ResourceList([], new TextBlock(model.EmptyMessage).Style(StraumrStyleService.MutedText), model.ConfirmLabel)
        {
            AutoFocus = true,
            SelectsOnHover = true
        };
        _list.ItemActivated += Choose;
        var filter = new ResourceFilter(model.Placeholder, ApplyFilter, () => _list);
        filter.AttachCommands(_list);
        var cancel = new Button("Cancel");
        cancel.SetStyle(StraumrStyleService.Button);
        var confirm = new Button(model.ConfirmLabel);
        confirm.SetStyle(StraumrStyleService.PrimaryButton);
        confirm.IsEnabled(() => (uint)_list.SelectedIndex < (uint)_visible.Count);
        confirm.Click(() => Choose(_list.SelectedIndex));
        ButtonRowHelpers.Hover(cancel, confirm);
        VStack content = new VStack().Spacing(1).HorizontalAlignment(Align.Stretch);
        if (model.Prompt is { } prompt)
        {
            content.Add(new TextBlock(prompt).Style(StraumrStyleService.MutedText).Wrap(true));
        }

        content.Add(filter.Root);
        content.Add(ResourceScreenLayoutHelpers.Scrollable(_list).MinHeight(3).MaxHeight(model.MaxHeight));
        content.Add(new HStack(cancel, confirm).Spacing(1).HorizontalAlignment(Align.End));
        _dialog = StraumrDialogHelpers.Create(new TextBlock(model.Title).Style(StraumrStyleService.AccentText), content, model.Width);
        cancel.Click(() => _dialog.Close());
        ApplyFilter(string.Empty);
    }

    public void Show() => TuiWindowHelpers.Show(_dialog);

    private void ApplyFilter(string query)
    {
        List<(T Item, ResourceRowModel Row)> rows = _rows(query).ToList();
        _visible = rows.Select(row => row.Item).ToList();
        _list.SetRows(rows.Select(row => row.Row));
        _list.SelectedIndex = _visible.Count > 0 ? 0 : -1;
    }

    private void Choose(int index)
    {
        if ((uint)index >= (uint)_visible.Count)
        {
            return;
        }

        _dialog.Close();
        _choose(_visible[index]);
    }
}
