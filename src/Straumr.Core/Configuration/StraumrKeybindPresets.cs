using System.Collections.ObjectModel;

namespace Straumr.Core.Configuration;

public static class StraumrKeybindPresets
{
    private static readonly IReadOnlyDictionary<string, string> Empty = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>());
    private static readonly Dictionary<string, IReadOnlyDictionary<string, string>> Presets = new(StringComparer.OrdinalIgnoreCase)
    {
        ["vim"] = Empty,
        ["emacs"] = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>
        {
            ["Straumr.OpenCommandPrompt"] = "Alt+x",
            ["Straumr.Shortcuts"] = "?",
            ["Straumr.NextPane"] = "Ctrl+f",
            ["Straumr.PreviousPane"] = "Ctrl+b",
            ["Straumr.FocusPanel1"] = "Alt+1",
            ["Straumr.FocusPanel2"] = "Alt+2",
            ["Straumr.FocusPanel3"] = "Alt+3",
            ["Straumr.FocusPanel4"] = "Alt+4",
            ["Straumr.Zoom"] = "Alt+z",
            ["Straumr.Find"] = "Alt+g",
            ["Straumr.SwitchWorkspace"] = "Alt+o",
            ["ResponseBody.Tree"] = "t",
            ["ResponseBody.CopyPath"] = "w",
            ["ResponseBody.Query"] = "Ctrl+s",
            ["ResourceList.Next"] = "Ctrl+n",
            ["ResourceList.Previous"] = "Ctrl+p",
            ["ResourceList.First"] = "Home",
            ["ResourceList.Last"] = "End",
            ["ResourceList.PageDown"] = "Ctrl+v",
            ["ResourceList.PageUp"] = "PageUp",
            ["ScrollableContent.Next"] = "Ctrl+n",
            ["ScrollableContent.Previous"] = "Ctrl+p",
            ["ScrollableContent.Top"] = "Home",
            ["ScrollableContent.Bottom"] = "End",
            ["ScrollableContent.PageDown"] = "Ctrl+v",
            ["ScrollableContent.PageUp"] = "PageUp",
            ["Select.Next"] = "Ctrl+n",
            ["Select.Previous"] = "Ctrl+p",
            ["Select.First"] = "Home",
            ["Select.Last"] = "End",
            ["Cli.Next"] = "Ctrl+n",
            ["Cli.NextUpper"] = "none",
            ["Cli.Previous"] = "Ctrl+p",
            ["Cli.PreviousUpper"] = "none",
            ["Cli.First"] = "Home",
            ["Cli.Last"] = "End",
            ["Cli.Search"] = "Ctrl+s",
            ["ResourceFilter.Open"] = "Ctrl+s",
            ["ResourceScreen.ResizeLeft"] = "Alt+Left",
            ["ResourceScreen.ResizeRight"] = "Alt+Right",
            ["ResourceScreen.ResizeUp"] = "Alt+Up",
            ["ResourceScreen.ResizeDown"] = "Alt+Down",
            ["Workspace.Create"] = "c",
            ["Workspace.Edit"] = "e",
            ["Workspace.Copy"] = "Alt+w",
            ["Workspace.Delete"] = "d",
            ["Workspace.Import"] = "i",
            ["Workspace.Export"] = "x",
            ["Request.New"] = "c",
            ["Request.Edit"] = "e",
            ["Request.Copy"] = "Alt+w",
            ["Request.CopyToWorkspace"] = "Alt+c",
            ["Request.Delete"] = "d",
            ["Request.EditJson"] = "Ctrl+e",
            ["Request.Send"] = "s",
            ["Request.Fullscreen"] = "v",
            ["Request.Export"] = "x",
            ["Auth.New"] = "c",
            ["Auth.Edit"] = "e",
            ["Auth.Copy"] = "Alt+w",
            ["Auth.CopyToWorkspace"] = "Alt+c",
            ["Auth.Delete"] = "d",
            ["Auth.EditJson"] = "Ctrl+e",
            ["Auth.Send"] = "s",
            ["Auth.ExtractHelp"] = "i",
            ["Variable.New"] = "c",
            ["Variable.Fetch"] = "s",
            ["Variable.Edit"] = "e",
            ["Variable.Copy"] = "Alt+w",
            ["Variable.CopyToWorkspace"] = "Alt+c",
            ["Variable.Delete"] = "d",
            ["Variable.EditJson"] = "Ctrl+e",
            ["Secret.New"] = "c",
            ["Secret.Edit"] = "e",
            ["Secret.Copy"] = "Alt+w",
            ["Secret.Delete"] = "d",
            ["Secret.EditJson"] = "Ctrl+e",
            ["Response.Send"] = "s",
            ["ResponseBody.Format"] = "b",
            ["ResponseBody.Highlight"] = "c",
            ["ResponseBody.Copy"] = "Alt+w",
            ["ResponseBody.Open"] = "e",
            ["Headers.Copy"] = "Alt+w",
            ["Headers.Expand"] = "e",
            ["ContentField.Edit"] = "e",
            ["ContentField.Edit.Control"] = "Ctrl+e",
            ["EditorField.Edit"] = "e",
            ["KeyValueField.Add"] = "c",
            ["KeyValueField.Edit"] = "e",
            ["KeyValueField.Remove"] = "d",
            ["BrowserDialog.Select"] = "s",
            ["BrowserDialog.New"] = "c",
            ["BrowserDialog.Rename"] = "e",
            ["BrowserDialog.Delete"] = "d",
            ["CommandPrompt.Cancel"] = "Ctrl+g",
            ["ResourceFilter.Cancel"] = "Ctrl+g",
            ["StraumrDialog.Cancel"] = "Ctrl+g",
            ["ConfirmDialog.Cancel"] = "Ctrl+g",
            ["BrowserDialog.Cancel"] = "Ctrl+g",
            ["BrowserDialog.Location.Cancel"] = "Ctrl+g",
            ["SecretSuggestions.Dismiss"] = "Ctrl+g",
            ["Editor.Close"] = "Ctrl+g",
            ["Response.Back"] = "Ctrl+g",
            ["Response.Cancel"] = "Ctrl+g",
            ["Auth.Cancel"] = "Ctrl+g",
            ["Cli.Cancel"] = "Ctrl+g"
        }),

        ["commander"] = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>
        {
            ["Straumr.NextPane"] = "Right",
            ["Straumr.NextPaneAlternate"] = "none",
            ["Straumr.PreviousPane"] = "Left",
            ["Straumr.PreviousPaneAlternate"] = "none",
            ["Straumr.FocusPanel1"] = "Alt+1",
            ["Straumr.FocusPanel2"] = "Alt+2",
            ["Straumr.FocusPanel3"] = "Alt+3",
            ["Straumr.FocusPanel4"] = "Alt+4",
            ["Straumr.Zoom"] = "Shift+F3",
            ["Straumr.Find"] = "Alt+F7",
            ["Straumr.SwitchWorkspace"] = "Alt+F1",
            ["ResponseBody.Tree"] = "Ctrl+t",
            ["ResponseBody.CopyPath"] = "Ctrl+Insert",
            ["ResponseBody.Query"] = "Ctrl+s",
            ["ResourceList.Next"] = "Down",
            ["ResourceList.Previous"] = "Up",
            ["ResourceList.First"] = "Home",
            ["ResourceList.Last"] = "End",
            ["ScrollableContent.Next"] = "Down",
            ["ScrollableContent.Previous"] = "Up",
            ["ScrollableContent.Top"] = "Home",
            ["ScrollableContent.Bottom"] = "End",
            ["Select.Next"] = "Down",
            ["Select.Previous"] = "Up",
            ["Select.First"] = "Home",
            ["Select.Last"] = "End",
            ["Cli.Next"] = "Down",
            ["Cli.Previous"] = "Up",
            ["Cli.First"] = "Home",
            ["Cli.Last"] = "End",
            ["Cli.NextUpper"] = "none",
            ["Cli.PreviousUpper"] = "none",
            ["Cli.Search"] = "Ctrl+s",
            ["Straumr.OpenCommandPrompt"] = "F9",
            ["Straumr.Shortcuts"] = "F1",
            ["ResourceFilter.Open"] = "Ctrl+s",
            ["ResourceScreen.ResizeLeft"] = "Ctrl+Left",
            ["ResourceScreen.ResizeRight"] = "Ctrl+Right",
            ["ResourceScreen.ResizeUp"] = "Ctrl+Up",
            ["ResourceScreen.ResizeDown"] = "Ctrl+Down",
            ["Editor.Save"] = "F2",
            ["Editor.SaveAndClose"] = "Shift+F2",
            ["Workspace.Create"] = "F7",
            ["Workspace.Edit"] = "F4",
            ["Workspace.Copy"] = "F5",
            ["Workspace.Delete"] = "F8",
            ["Workspace.Import"] = "Shift+F2",
            ["Workspace.Export"] = "Shift+F1",
            ["Request.New"] = "F7",
            ["Request.Edit"] = "F4",
            ["Request.Copy"] = "F5",
            ["Request.CopyToWorkspace"] = "Shift+F5",
            ["Request.Delete"] = "F8",
            ["Request.EditJson"] = "Shift+F4",
            ["Request.Send"] = "F6",
            ["Request.Fullscreen"] = "F3",
            ["Request.Export"] = "Shift+F1",
            ["Auth.New"] = "F7",
            ["Auth.Edit"] = "F4",
            ["Auth.Copy"] = "F5",
            ["Auth.CopyToWorkspace"] = "Shift+F5",
            ["Auth.Delete"] = "F8",
            ["Auth.EditJson"] = "Shift+F4",
            ["Auth.Send"] = "F6",
            ["Auth.ExtractHelp"] = "none",
            ["Variable.New"] = "F7",
            ["Variable.Fetch"] = "F6",
            ["Variable.Edit"] = "F4",
            ["Variable.Copy"] = "F5",
            ["Variable.CopyToWorkspace"] = "Shift+F5",
            ["Variable.Delete"] = "F8",
            ["Variable.EditJson"] = "Shift+F4",
            ["Secret.New"] = "F7",
            ["Secret.Edit"] = "F4",
            ["Secret.Copy"] = "F5",
            ["Secret.Delete"] = "F8",
            ["Secret.EditJson"] = "Shift+F4",
            ["Response.Send"] = "F6",
            ["ResponseBody.Format"] = "Ctrl+b",
            ["ResponseBody.Highlight"] = "Alt+h",
            ["ResponseBody.Copy"] = "F5",
            ["ResponseBody.Open"] = "Shift+F4",
            ["Headers.Copy"] = "F5",
            ["Headers.Expand"] = "Alt+e",
            ["ContentField.Edit"] = "F4",
            ["ContentField.Edit.Control"] = "Shift+F4",
            ["EditorField.Edit"] = "F4",
            ["KeyValueField.Add"] = "F7",
            ["KeyValueField.Edit"] = "F4",
            ["KeyValueField.Remove"] = "F8",
            ["BrowserDialog.Select"] = "Insert",
            ["BrowserDialog.New"] = "F7",
            ["BrowserDialog.Rename"] = "F4",
            ["BrowserDialog.Delete"] = "F8"
        }),

        ["client"] = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>
        {
            ["Straumr.NextPane"] = "Right",
            ["Straumr.NextPaneAlternate"] = "none",
            ["Straumr.PreviousPane"] = "Left",
            ["Straumr.PreviousPaneAlternate"] = "none",
            ["Straumr.FocusPanel1"] = "Alt+1",
            ["Straumr.FocusPanel2"] = "Alt+2",
            ["Straumr.FocusPanel3"] = "Alt+3",
            ["Straumr.FocusPanel4"] = "Alt+4",
            ["Straumr.Zoom"] = "Alt+z",
            ["Straumr.Find"] = "Ctrl+k",
            ["Straumr.SwitchWorkspace"] = "Alt+w",
            ["ResponseBody.Tree"] = "Alt+t",
            ["ResponseBody.CopyPath"] = "Alt+c",
            ["ResponseBody.Query"] = "Ctrl+f",
            ["ResourceList.Next"] = "Down",
            ["ResourceList.Previous"] = "Up",
            ["ResourceList.First"] = "Home",
            ["ResourceList.Last"] = "End",
            ["ScrollableContent.Next"] = "Down",
            ["ScrollableContent.Previous"] = "Up",
            ["ScrollableContent.Top"] = "Home",
            ["ScrollableContent.Bottom"] = "End",
            ["Select.Next"] = "Down",
            ["Select.Previous"] = "Up",
            ["Select.First"] = "Home",
            ["Select.Last"] = "End",
            ["Cli.Next"] = "Down",
            ["Cli.Previous"] = "Up",
            ["Cli.First"] = "Home",
            ["Cli.Last"] = "End",
            ["Cli.NextUpper"] = "none",
            ["Cli.PreviousUpper"] = "none",
            ["Cli.Search"] = "Ctrl+f",
            ["Straumr.OpenCommandPrompt"] = "Ctrl+p",
            ["Straumr.Shortcuts"] = "F1",
            ["ResourceFilter.Open"] = "Ctrl+f",
            ["ResourceScreen.ResizeLeft"] = "Ctrl+Shift+Left",
            ["ResourceScreen.ResizeRight"] = "Ctrl+Shift+Right",
            ["ResourceScreen.ResizeUp"] = "Ctrl+Shift+Up",
            ["ResourceScreen.ResizeDown"] = "Ctrl+Shift+Down",
            ["Workspace.Create"] = "Ctrl+n",
            ["Workspace.Edit"] = "F2",
            ["Workspace.Copy"] = "Ctrl+d",
            ["Workspace.Delete"] = "Delete",
            ["Workspace.Import"] = "Ctrl+o",
            ["Workspace.Export"] = "Alt+x",
            ["Request.New"] = "Ctrl+n",
            ["Request.Edit"] = "F2",
            ["Request.Copy"] = "Ctrl+d",
            ["Request.CopyToWorkspace"] = "Ctrl+Shift+d",
            ["Request.Delete"] = "Delete",
            ["Request.EditJson"] = "Ctrl+e",
            ["Request.Send"] = "Ctrl+r",
            ["Request.Fullscreen"] = "Alt+v",
            ["Request.Export"] = "Alt+x",
            ["Auth.New"] = "Ctrl+n",
            ["Auth.Edit"] = "F2",
            ["Auth.Copy"] = "Ctrl+d",
            ["Auth.CopyToWorkspace"] = "Ctrl+Shift+d",
            ["Auth.Delete"] = "Delete",
            ["Auth.EditJson"] = "Ctrl+e",
            ["Auth.Send"] = "Ctrl+r",
            ["Auth.ExtractHelp"] = "none",
            ["Variable.New"] = "Ctrl+n",
            ["Variable.Fetch"] = "Ctrl+r",
            ["Variable.Edit"] = "F2",
            ["Variable.Copy"] = "Ctrl+d",
            ["Variable.CopyToWorkspace"] = "Ctrl+Shift+d",
            ["Variable.Delete"] = "Delete",
            ["Variable.EditJson"] = "Ctrl+e",
            ["Secret.New"] = "Ctrl+n",
            ["Secret.Edit"] = "F2",
            ["Secret.Copy"] = "Ctrl+d",
            ["Secret.Delete"] = "Delete",
            ["Secret.EditJson"] = "Ctrl+e",
            ["Response.Send"] = "Ctrl+r",
            ["ResponseBody.Format"] = "Ctrl+b",
            ["ResponseBody.Highlight"] = "Alt+h",
            ["ResponseBody.Copy"] = "Ctrl+c",
            ["ResponseBody.Open"] = "Ctrl+e",
            ["Headers.Copy"] = "Ctrl+c",
            ["Headers.Expand"] = "Alt+e",
            ["ContentField.Edit"] = "F2",
            ["ContentField.Edit.Control"] = "Ctrl+e",
            ["EditorField.Edit"] = "F2",
            ["KeyValueField.Add"] = "Ctrl+n",
            ["KeyValueField.Edit"] = "F2",
            ["KeyValueField.Remove"] = "Delete",
            ["BrowserDialog.Select"] = "Alt+s",
            ["BrowserDialog.New"] = "Ctrl+n",
            ["BrowserDialog.Rename"] = "F2",
            ["BrowserDialog.Delete"] = "Delete"
        })
    };

    public static IReadOnlyList<string> Names { get; } = Array.AsReadOnly(new[] { "vim", "emacs", "commander", "client" });

    public static bool TryGet(string? name, out IReadOnlyDictionary<string, string> bindings)
    {
        if (Presets.TryGetValue(string.IsNullOrWhiteSpace(name) ? "vim" : name.Trim(), out IReadOnlyDictionary<string, string>? found))
        {
            bindings = found;
            return true;
        }
        bindings = Empty;
        return false;
    }

    public static string Hint(string name, string action)
    {
        TryGet(name, out IReadOnlyDictionary<string, string> bindings);
        return bindings.TryGetValue(action, out string? value) ? value : StraumrKeybinds.Defaults[action];
    }

    public static IReadOnlyDictionary<string, string> Resolve(string? name)
    {
        TryGet(name, out IReadOnlyDictionary<string, string> bindings);
        return new ReadOnlyDictionary<string, string>(StraumrKeybinds.Defaults.ToDictionary(
            pair => pair.Key,
            pair => bindings.TryGetValue(pair.Key, out string? value) ? value : pair.Value,
            StringComparer.Ordinal));
    }

    public static string Identify(IReadOnlyDictionary<string, string> keybinds) =>
        Names.FirstOrDefault(name => Presets[name].Count > 0 && Matches(Presets[name], keybinds)) ?? "vim";

    private static bool Matches(IReadOnlyDictionary<string, string> preset,
        IReadOnlyDictionary<string, string> keybinds)
    {
        int matched = 0;
        foreach ((string id, string value) in preset)
        {
            if (!keybinds.TryGetValue(id, out string? bound))
            {
                continue;
            }

            if (!string.Equals(bound?.Trim(), value, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            matched++;
        }

        return matched > 0;
    }
}
