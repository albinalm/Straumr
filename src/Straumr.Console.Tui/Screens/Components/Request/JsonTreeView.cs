using System.Text;
using System.Text.Json;
using Straumr.Core.Enums;
using XenoAtom.Terminal.UI;
using XenoAtom.Terminal.UI.Commands;
using XenoAtom.Terminal.UI.Controls;
using XenoAtom.Terminal.UI.Input;
using XenoAtom.Terminal.UI.Styling;
using XenoAtom.Terminal.UI.Text;

namespace Straumr.Console.Tui.Screens.Components.Request;

internal sealed class JsonTreeView
{
    private const string RootLabel = "root";
    private const string Placeholder = "…";
    private const string Separator = ": ";
    private static readonly Rune ObjectIcon = new('◆');
    private static readonly Rune ArrayIcon = new('≡');
    private static readonly Rune NoIcon = new(' ');

    private static readonly BindingAccessor<bool> Expanded = new("Expanded",
        node => ((JsonTreeNodeModel)node).IsExpanded,
        (node, value) => ((JsonTreeNodeModel)node).Expand(value));

    private readonly Action<string, bool> _notify;
    private readonly TreeView _tree = new();
    private readonly Func<bool> _expandAll;
    private JsonDocument? _document;

    public JsonTreeView(Action<string, bool> notify, Action? open, Func<bool> expandAll)
    {
        _notify = notify;
        _expandAll = expandAll;
        _tree.SetStyle(TreeViewStyle.Default with { IconResolver = (_, icon) => icon ?? NoIcon });
        AddHint("ResourceList.Next", "Next", CommandImportance.Primary, () => Move(_tree.SelectedIndex + 1));
        AddHint("ResourceList.Previous", "Prev", CommandImportance.Primary, () => Move(_tree.SelectedIndex - 1));
        AddHint("ResourceList.First", "First", CommandImportance.Secondary, () => Move(0));
        AddHint("ResourceList.Last", "Last", CommandImportance.Secondary, () => Move(VisibleCount() - 1));
        AddHint("ResponseBody.Copy", "Copy value", CommandImportance.Primary, CopyValue);
        AddHint("ResponseBody.CopyPath", "Copy path", CommandImportance.Primary, CopyPath);
        AddCommand("JsonTree.ExpandAll", "Expand all", () => Fold(true));
        AddCommand("JsonTree.ExpandAll.Shifted", "Expand all", () => Fold(true), CommandPresentation.None);
        AddCommand("JsonTree.CollapseAll", "Collapse all", () => Fold(false));
        if (open is not null)
        {
            AddCommand("ResponseBody.Open", "Open in editor", open);
        }

        _tree.KeyDown((_, e) => OnKey(e));
    }

    public Visual Root => _tree;

    public bool HasContent => _tree.Roots.Count > 0;

    public string? SelectedPath => Selected?.Path;

    private JsonTreeNodeModel? Selected => _tree.SelectedNode?.Data as JsonTreeNodeModel;

    public bool Load(string body)
    {
        Clear();
        try
        {
            _document = JsonDocument.Parse(body);
        }
        catch (JsonException)
        {
            return false;
        }

        if (_document.RootElement.ValueKind is not (JsonValueKind.Object or JsonValueKind.Array))
        {
            Clear();
            return false;
        }

        TreeNode root = Build(_document.RootElement, null, false, string.Empty);
        _tree.Roots.Add(root);
        if (_expandAll())
        {
            SetExpanded(root.Data as JsonTreeNodeModel, true);
        }
        else
        {
            root.IsExpanded = true;
            foreach (TreeNode child in root.Children)
            {
                if (child.Data is JsonTreeNodeModel { IsContainer: true })
                {
                    child.IsExpanded = true;
                }
            }
        }

        _tree.SelectedIndex = 0;
        return true;
    }

    public void Clear()
    {
        _tree.Roots.Clear();
        _document?.Dispose();
        _document = null;
    }

    private TreeNode Build(JsonElement element, string? key, bool index, string path)
    {
        var model = new JsonTreeNodeModel(element, path, Populate);
        var node = new TreeNode(Header(element, key, index)) { Data = model };
        model.Node = node;
        if (model.IsContainer)
        {
            node.Icon = element.ValueKind == JsonValueKind.Array ? ArrayIcon : ObjectIcon;
            node.IconStyle = Style.None.WithForeground(StraumrStyleService.Muted);
            int count = element.ValueKind == JsonValueKind.Array ? element.GetArrayLength() : element.EnumerateObject().Count();
            node.AddRightVisual(new TextBlock(Badge(element.ValueKind, count)).Style(StraumrStyleService.MutedText));
            if (count > 0)
            {
                node.Children.Add(new TreeNode(new TextBlock(Placeholder).Style(StraumrStyleService.MutedText)));
            }
        }

        node.BindIsExpanded(new Binding<bool>(model, Expanded));
        return node;
    }

    private void Populate(JsonTreeNodeModel model)
    {
        if (model.Node is not { } node || !model.IsContainer)
        {
            return;
        }

        model.IsPopulated = true;
        node.Children.Clear();
        if (model.Element.ValueKind == JsonValueKind.Array)
        {
            int position = 0;
            foreach (JsonElement item in model.Element.EnumerateArray())
            {
                string segment = position.ToString();
                node.Children.Add(Build(item, segment, true, Join(model.Path, segment)));
                position++;
            }

            return;
        }

        foreach (JsonProperty property in model.Element.EnumerateObject())
        {
            node.Children.Add(Build(property.Value, property.Name, false, Join(model.Path, property.Name)));
        }
    }

    private static string Join(string path, string segment) => path.Length == 0 ? segment : $"{path}.{segment}";

    private static string Badge(JsonValueKind kind, int count) =>
        kind == JsonValueKind.Array ? $"[ {CountFormatting.Label(count, "item")} ]" : $"{{ {CountFormatting.Label(count, "key")} }}";

    private static Visual Header(JsonElement element, string? key, bool index)
    {
        string label = key is null ? RootLabel : index ? key : $"\"{key}\"";
        Style labelStyle = key is null ? StraumrStyleService.CodeNote : index ? StraumrStyleService.CodeNumber : StraumrStyleService.CodeKey;
        if (element.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
        {
            return new Paragraph(label).Runs([new StyledRun(0, label.Length, labelStyle)]).Trimming(TextTrimming.EndEllipsis);
        }

        string value = element.GetRawText();
        string text = string.Concat(label, Separator, value);
        return new Paragraph(text)
            .Runs([
                new StyledRun(0, label.Length, labelStyle),
                new StyledRun(label.Length, Separator.Length, StraumrStyleService.CodePunctuation),
                new StyledRun(label.Length + Separator.Length, value.Length, ValueStyle(element.ValueKind))
            ])
            .Trimming(TextTrimming.EndEllipsis);
    }

    private static Style ValueStyle(JsonValueKind kind) => kind switch
    {
        JsonValueKind.String => StraumrStyleService.CodeString,
        JsonValueKind.Number => StraumrStyleService.CodeNumber,
        JsonValueKind.True or JsonValueKind.False => StraumrStyleService.CodeBoolean,
        JsonValueKind.Null => StraumrStyleService.CodeNull,
        _ => StraumrStyleService.CodePlain
    };

    private void Fold(bool expanded)
    {
        TreeNode? node = _tree.SelectedNode;
        while (node is not null && node.Data is not JsonTreeNodeModel { IsContainer: true })
        {
            node = node.Parent;
        }

        if (node?.Data is not JsonTreeNodeModel container)
        {
            return;
        }

        SetExpanded(container, expanded);
        int index = 0;
        foreach (TreeNode root in _tree.Roots)
        {
            if (RowOf(root, node, ref index))
            {
                Move(index);
                return;
            }
        }
    }

    private static bool RowOf(TreeNode current, TreeNode target, ref int index)
    {
        if (ReferenceEquals(current, target))
        {
            return true;
        }

        index++;
        if (!current.IsExpanded)
        {
            return false;
        }

        foreach (TreeNode child in current.Children)
        {
            if (RowOf(child, target, ref index))
            {
                return true;
            }
        }

        return false;
    }

    private static void SetExpanded(JsonTreeNodeModel? model, bool expanded)
    {
        if (model?.Node is not { } node || !model.IsContainer)
        {
            return;
        }

        node.IsExpanded = expanded;
        if (!model.IsPopulated)
        {
            return;
        }

        foreach (TreeNode child in node.Children)
        {
            SetExpanded(child.Data as JsonTreeNodeModel, expanded);
        }
    }

    private void Move(int index) => _tree.SelectedIndex = Math.Clamp(index, 0, Math.Max(0, VisibleCount() - 1));

    private void OnKey(KeyEventArgs e)
    {
        int current = _tree.SelectedIndex;
        int? target =
            TuiKeybindHelpers.Matches("ResourceList.Next", e) ? current + 1 :
            TuiKeybindHelpers.Matches("ResourceList.Previous", e) ? current - 1 :
            TuiKeybindHelpers.Matches("ResourceList.First", e) ? 0 :
            TuiKeybindHelpers.Matches("ResourceList.Last", e) ? VisibleCount() - 1 :
            null;
        if (target is { } index)
        {
            Move(index);
            e.Handled = true;
            return;
        }

        if (TuiKeybindHelpers.Matches("ResponseBody.CopyPath", e))
        {
            CopyPath();
            e.Handled = true;
        }
        else if (TuiKeybindHelpers.Matches("ResponseBody.Copy", e))
        {
            CopyValue();
            e.Handled = true;
        }
    }

    private int VisibleCount() => _tree.Roots.Sum(Visible);

    private static int Visible(TreeNode node) =>
        1 + (node.IsExpanded ? node.Children.Sum(Visible) : 0);

    private void CopyValue()
    {
        if (Selected is not { } model)
        {
            return;
        }

        string raw = model.Element.GetRawText();
        string value = model.Element.ValueKind switch
        {
            JsonValueKind.String => model.Element.GetString() ?? string.Empty,
            JsonValueKind.Object or JsonValueKind.Array when ContentFormatHelpers.TryFormat(ContentLanguage.Json, raw, true,
                out string? formatted) => formatted,
            _ => raw
        };
        Copy(value, model.Path.Length == 0 ? "Copied the whole body" : $"Copied {model.Path}");
    }

    private void CopyPath()
    {
        if (Selected is not { } model)
        {
            return;
        }

        if (model.Path.Length == 0)
        {
            _notify("The root has no path.", true);
            return;
        }

        Copy(model.Path, $"Copied the path {model.Path}");
    }

    private void Copy(string text, string done)
    {
        try
        {
            bool copied = _tree.App?.Terminal.Clipboard.TrySetText(text) == true;
            _notify(copied ? done : "Clipboard is unavailable in this terminal.", !copied);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException or NotSupportedException)
        {
            _notify($"Cannot copy: {exception.Message}", true);
        }
    }

    private void AddHint(string id, string label, CommandImportance importance, Action execute) =>
        _tree.AddCommand(new Command
        {
            Id = id,
            LabelMarkup = label,
            Gesture = TuiKeybindHelpers.Get(id),
            Importance = importance,
            Presentation = CommandPresentation.CommandBar,
            RouteGesture = false,
            CanExecute = _ => HasContent,
            Execute = _ => execute()
        });

    private void AddCommand(string id, string label, Action execute,
        CommandPresentation presentation = CommandPresentation.CommandBar) =>
        _tree.AddCommand(new Command
        {
            Id = id,
            LabelMarkup = label,
            Gesture = TuiKeybindHelpers.Get(id),
            Importance = CommandImportance.Secondary,
            Presentation = presentation,
            CanExecute = _ => HasContent,
            ConsumesGestureWhenUnavailable = false,
            Execute = _ => execute()
        });
}
