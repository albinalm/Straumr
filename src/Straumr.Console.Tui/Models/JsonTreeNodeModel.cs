using System.Text.Json;
using XenoAtom.Terminal.UI.Controls;

namespace Straumr.Console.Tui.Models;

internal sealed class JsonTreeNodeModel(JsonElement element, string path, Action<JsonTreeNodeModel> populate)
{
    public JsonElement Element { get; } = element;

    public string Path { get; } = path;

    public TreeNode? Node { get; set; }

    public bool IsExpanded { get; private set; }

    public bool IsPopulated { get; set; }

    public bool IsContainer => Element.ValueKind is JsonValueKind.Object or JsonValueKind.Array;

    public void Expand(bool expanded)
    {
        IsExpanded = expanded;
        if (expanded && !IsPopulated)
        {
            populate(this);
        }
    }
}
