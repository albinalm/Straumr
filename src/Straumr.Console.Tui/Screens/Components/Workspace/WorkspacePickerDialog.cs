using Straumr.Console.Tui.Screens.Components.Shared;
using Straumr.Core.Models;

namespace Straumr.Console.Tui.Screens.Components.Workspace;

internal static class WorkspacePickerDialog
{
    public static PickerDialog<StraumrWorkspace> CopyTo(string entityName, IReadOnlyList<StraumrWorkspace> workspaces,
        Action<StraumrWorkspace> select) =>
        Create(new PickerDialogModel("Copy to workspace", $"Choose a destination for {entityName}", "filter workspaces",
            "No workspaces match this filter.", "Copy here"), workspaces, null, select);

    public static PickerDialog<StraumrWorkspace> Use(IReadOnlyList<StraumrWorkspace> workspaces, Guid? current,
        Action<StraumrWorkspace> select) =>
        Create(new PickerDialogModel("Switch workspace", null, "filter workspaces", "No workspaces match this filter.", "Use"),
            workspaces, current, select);

    private static PickerDialog<StraumrWorkspace> Create(PickerDialogModel model, IReadOnlyList<StraumrWorkspace> workspaces,
        Guid? current, Action<StraumrWorkspace> select) =>
        new(model, query => workspaces
            .Where(workspace => workspace.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
            .Select(workspace => (workspace, new ResourceRowModel(workspace.Name, IsCurrent: workspace.Id == current))), select);
}
