using XenoAtom.Terminal.UI;

namespace Straumr.Console.Tui.Interfaces;

public interface ITuiScreen
{
    TuiScreen Kind { get; }
    Visual Root { get; }
    Visual FocusTarget { get; }
    string? ActiveWorkspaceName { get; }
    IReadOnlyList<TuiCommandModel> PromptCommands { get; }
    IEnumerable<TuiFinderItemModel> FinderItems();
    event Action<TuiCommandResultModel>? NotificationRequested;
    event Action<TuiExternalActionModel>? ExternalActionRequested;

    event Action? TransientScreenOpened;

    event Action? TransientScreenClosed;
    Task LoadAsync(CancellationToken cancellationToken);
    Task UpdateAsync(CancellationToken cancellationToken);
}
