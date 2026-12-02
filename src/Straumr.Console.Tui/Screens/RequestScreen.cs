using System.Globalization;
using System.Text.Json;
using Straumr.Console.Tui.Screens.Components.Editor;
using Straumr.Console.Tui.Screens.Components.Request;
using Straumr.Console.Tui.Screens.Components.Shared;
using Straumr.Core.Configuration;
using Straumr.Core.Enums;
using Straumr.Core.Exceptions;
using Straumr.Core.Extensions;
using Straumr.Core.Helpers;
using Straumr.Core.Models;
using Straumr.Core.Services.Interfaces;
using XenoAtom.Terminal.UI;
using XenoAtom.Terminal.UI.Commands;
using XenoAtom.Terminal.UI.Controls;
using XenoAtom.Terminal.UI.Styling;
using XenoAtom.Terminal.UI.Text;
using ResourceList = Straumr.Console.Tui.Screens.Components.Shared.ResourceList;
using ScrollableContent = Straumr.Console.Tui.Screens.Components.Shared.ScrollableContent;

namespace Straumr.Console.Tui.Screens;

public sealed class RequestScreen : ITuiScreen
{
    private const string PaneLayoutKey = nameof(TuiScreen.Requests);
    private const int BodyPage = 0;
    private const string EditBodyCommandId = "Request.EditBody";
    private const int ParamsPage = 2;
    private const int SentPage = 2;
    private const int NetworkPage = 3;
    private const string MarkDiffCommandId = "Response.MarkDiff";
    private static readonly TimeSpan CoverDelay = TimeSpan.FromMilliseconds(120);
    private readonly ScrollableContent _authView;
    private readonly State<RequestAuthenticationModel?> _authentication = new(null);
    private readonly IStraumrAuthService _auths;
    private readonly State<int> _count = new(0);
    private readonly State<int> _historyCount = new(0);
    private readonly State<int> _historyIndex = new(0);
    private readonly EntityWorkspaceCopyFlow _copyFlow;
    private readonly ResponseCaptureFlow _captureFlow;
    private readonly ResponseBodyReader? _reader;
    private readonly ExternalEditorService _editor;
    private readonly State<string> _emptyMessage = new("Loading requests…");
    private readonly IStraumrFileService _files;
    private readonly ResourceFilter _filter;
    private readonly ResourceList _list;
    private readonly State<bool> _loadError = new(false);
    private readonly State<bool> _loading = new(true);
    private readonly State<int> _matchCount = new(0);
    private readonly State<string> _query = new(string.Empty);
    private readonly BodyPreviewService _requestBody;
    private readonly HeadersView _requestHeaders;
    private readonly PreviewPane _requestPreview;
    private readonly IStraumrRequestService _requests;
    private readonly BodyPreviewService _responseBody;
    private readonly State<bool> _responseFailed = new(false);
    private readonly HeadersView _responseHeaders;
    private readonly PreviewPane _responsePreview;
    private readonly HeadersView _sentHeaders;
    private readonly State<string> _responseSummary = new("Not sent");
    private readonly State<TextBlockStyle?> _responseStatus = new(null);
    private readonly State<string?> _arrival = new(null);
    private readonly State<ZoomModel> _zoom = new(ZoomModel.None);
    private readonly State<StraumrResponse?> _diffBase = new(null);
    private readonly SendLogService _log;
    private readonly ResourceList? _logList;
    private readonly State<int> _logCount = new(0);
    private readonly SendProgressTracker? _sendProgress;
    private readonly State<ResolvedUrlModel?> _resolvedUrl = new(null);
    private readonly State<RequestScreenItemModel?> _shownItem = new(null);
    private readonly State<bool> _covered = new(false);
    private readonly Dictionary<Guid, ResolvedUrlModel> _resolvedUrls = [];
    private readonly Dictionary<(Guid Workspace, Guid Request), StraumrResponse> _responses = [];
    private readonly IStraumrSecretService _secrets;
    private readonly ReferencesView _referencesView;
    private readonly IStraumrVariableService _variables;
    private readonly IResponsePresenter _presenter;
    private readonly State<int> _selectedIndex = new(-1);
    private readonly IStraumrSettingsService _settings;
    private readonly PaneSplits _splits;

    private readonly IStraumrStateService _state;
    private readonly State<List<RequestScreenItemModel>> _visible = new([]);
    private readonly IStraumrWorkspaceService _workspaces;
    private Guid? _displayedId;
    private long _selectionLoad;
    private IReadOnlyList<StraumrStoredResponse> _history = [];
    private List<SendLogEntryModel> _logEntries = [];
    private int _logVersion = -1;
    private Guid? _logWorkspace;
    private DateTimeOffset? _pendingLogSent;
    private long? _logFollowed;
    private StraumrResponse? _shown;
    private readonly State<StraumrRequest?> _asSent = new(null);
    private bool _fromLog;
    private Guid? _diffRequestId;
    private Guid? _sendingId;
    private Guid? _referencesRequestId;

    private Guid? _editingId;

    private string? _editorNotice;
    private RequestEditor? _editorView;
    private List<RequestScreenItemModel> _items = [];

    private Guid? _pendingDeleteId;
    private (Guid Id, RequestExportFormat Format, bool IncludeSecrets)? _pendingExport;

    private Func<CancellationToken, Task<TuiCommandResultModel>>? _pendingSave;
    private Guid? _pendingSend;
    private string? _responseNotice;
    private bool _savePaneLayout;
    private CancellationTokenSource? _sendCancellation;
    private StraumrWorkspaceEntry? _workspace;

    private IReadOnlyList<StraumrAuth> _workspaceAuths = [];

    public RequestScreen(IStraumrStateService state, IStraumrWorkspaceService workspaces,
        IStraumrRequestService requests, IStraumrAuthService auths, IStraumrSecretService secrets,
        IStraumrVariableService variables, IStraumrFileService files, IStraumrSettingsService settings,
        ExternalEditorService editor, IStraumrEntityCopyService entityCopies, SendLogService log)
    {
        (_state, _workspaces, _requests, _auths, _secrets, _variables, _files, _settings, _editor, _log) =
            (state, workspaces, requests, auths, secrets, variables, files, settings, editor, log);
        _requestHeaders = new HeadersView(Notify);
        _responseHeaders = new HeadersView(Notify);
        _sentHeaders = new HeadersView(Notify);
        _authView = new ScrollableContent(new ComputedVisual(BuildAuthentication));
        _referencesView = new ReferencesView(reference => ReferenceRequested?.Invoke(reference));
        _captureFlow = new ResponseCaptureFlow(variables, requests, result => NotificationRequested?.Invoke(result));
        _reader = StraumrStyleService.IsModern
            ? new ResponseBodyReader(Notify, () => _settings.ResponseHighlightLimit, OpenReaderBody, BeginCapture,
                () => _settings.ResponseExpandTree)
            : null;
        _requestPreview = StraumrStyleService.IsModern
            ? PreviewPane.InBorder(PreviewPanePageModel.Text("Body"),
                PreviewPanePageModel.Custom("Headers", _requestHeaders.Root, () => _requestHeaders.FocusTarget),
                PreviewPanePageModel.Text("Params"),
                PreviewPanePageModel.Custom("Auth", _authView, () => _authView),
                PreviewPanePageModel.Custom("Refs", _referencesView.Root, () => _referencesView.FocusTarget))
            : new PreviewPane(PreviewPanePageModel.Text("Body"),
                PreviewPanePageModel.Custom("Headers", _requestHeaders.Root, () => _requestHeaders.FocusTarget),
                PreviewPanePageModel.Text("Params"));
        _responsePreview = StraumrStyleService.IsModern
            ? PreviewPane.InBorder(PreviewPanePageModel.Text("Body") with { Wrap = _reader!.Attach, FocusTarget = () => _reader.FocusTarget },
                PreviewPanePageModel.Custom("Headers", _responseHeaders.Root, () => _responseHeaders.FocusTarget),
                PreviewPanePageModel.Text("Sent"),
                PreviewPanePageModel.Text("Network"))
            : new PreviewPane(PreviewPanePageModel.Text("Body"),
                PreviewPanePageModel.Custom("Headers", _responseHeaders.Root, () => _responseHeaders.FocusTarget),
                PreviewPanePageModel.Custom("Sent headers", _sentHeaders.Root, () => _sentHeaders.FocusTarget),
                PreviewPanePageModel.Text("Network"));
        _requestBody = new BodyPreviewService(_requestPreview, Notify,
            () => BodyOptions with { Format = ResponseBodyFormat.Beautify });
        _responseBody = new BodyPreviewService(_responsePreview, Notify, () => BodyOptions,
            open: ViewBodyExternally);
        if (!StraumrStyleService.IsModern)
        {
            _responsePreview.Root.AddCommand(ActionCommand("Fullscreen", OpenResponse,
                () => _workspace is { } workspace && SelectedItem is { IsBroken: false } item
                      && _responses.ContainsKey((workspace.Id, item.Id)) && !_responsePreview.Root.IsTyping(),
                consumes: false));
        }
        StraumrPaneLayout paneLayout = state.State.PaneLayouts.GetValueOrDefault(PaneLayoutKey)
                                       ?? new StraumrPaneLayout();
        _splits = new PaneSplits(paneLayout.Panels, paneLayout.Sections, paneLayout.Stack);
        _splits.Changed += QueuePaneLayoutSave;
        _list = new ResourceList([], ResourceScreenLayoutHelpers.Message(
                new TextBlock(() => _emptyMessage.Value)
                    .Style(() => _loadError.Value ? StraumrStyleService.RedText : StraumrStyleService.MutedText)
                    .Wrap(true).Trimming(TextTrimming.EndEllipsis)),
            TuiKeybindHelpers.CombinedLabel("Edit", "Request.Edit"));
        _list.BindSelectedIndex(_selectedIndex);
        _list.ItemActivated += _ => RequestEdit();
        _filter = new ResourceFilter("filter requests", ApplyFilter, () => _list);
        _sendProgress = StraumrStyleService.IsModern ? new SendProgressTracker(() => _list) : null;
        _presenter = ResponsePresenterHelpers.Create(
            () => new ClassicResponsePresenter(() => ActiveWorkspaceName, () => BodyOptions, ViewBodyExternally,
                () => _sendCancellation?.Cancel(), id =>
                {
                    if (_sendCancellation is not null)
                    {
                        return false;
                    }

                    QueueSend(id);
                    return true;
                }, () => TransientScreenOpened?.Invoke(), () => TransientScreenClosed?.Invoke()),
            () => new InlineResponsePresenter(message => Notify(message, true), FocusResponse, () => ApplyFilter(_filter.Text), _sendProgress!.Label));
        if (_sendProgress is not null)
        {
            _sendProgress.Changed += progress =>
                _referencesView.SetResolving(SelectedItem?.Id == _sendingId && progress is { Phase: StraumrSendPhase.ResolvingVariable } resolving
                    ? resolving.Name
                    : null);
        }
        _list.AddCommand(ActionCommand("New", () => OpenEditor(null, false), () => _workspace is not null));
        _list.AddCommand(ActionCommand("Edit", RequestEdit, () => SelectedItem is not null,
            TuiKeybindHelpers.SecondaryPresentation("ResourceList.Activate")));
        _list.AddCommand(ActionCommand("Copy", () => OpenEditor(SelectedItem, true),
            () => SelectedItem is { IsBroken: false }));
        _copyFlow = new EntityWorkspaceCopyFlow(workspaces, entityCopies, result => NotificationRequested?.Invoke(result));
        _list.AddCommand(WorkspaceCopyFlow.Command("Request.CopyToWorkspace", ShowCopyToWorkspace,
            () => SelectedItem is { IsBroken: false } && _workspace is not null));
        _list.AddCommand(ActionCommand("Delete", ShowDeleteDialog, () => SelectedItem is not null));
        _list.AddCommand(ActionCommand("Export", ShowExportDialog, () => SelectedItem is { IsBroken: false }));
        foreach (Command command in ControlCommands("Request.EditJson", "Edit JSON",
                     () =>
                     {
                         if (SelectedItem is { } item) { NotifyIfFailed(EditAsJson(item)); }
                     },
                     () => SelectedItem is not null))
        {
            _list.AddCommand(command);
        }

        _list.AddCommand(SendCommand());
        _logList = StraumrStyleService.IsModern
            ? new ResourceList([], ResourceScreenLayoutHelpers.Message(new TextBlock("No sends yet.").Style(StraumrStyleService.MutedText)), "Show")
            : null;
        Root = StraumrStyleService.IsModern ? BuildModernLayout() : BuildClassicLayout();
        PromptCommands =
        [
            new TuiCommandModel("select", SelectRequestAsync) { Aliases = ["r"], ArgumentValues = RequestNames, ArgumentDescriptions = DescribeName },
            new TuiCommandModel("create", CreateRequestAsync) { Aliases = ["new"] },
            new TuiCommandModel("edit", EditRequestAsync) { ArgumentValues = RequestNames, ArgumentDescriptions = DescribeName },
            new TuiCommandModel("copy", CopyRequestAsync) { ArgumentValues = RequestNames, ArgumentDescriptions = DescribeName },
            new TuiCommandModel("copy-to", (argument, _) => Task.FromResult(OnSelected(argument, CopyToWorkspace)))
                { ArgumentValues = RequestNames, ArgumentDescriptions = DescribeName },
            new TuiCommandModel("delete", DeleteRequestAsync) { ArgumentValues = RequestNames, ArgumentDescriptions = DescribeName },
            new TuiCommandModel("send", SendRequestAsync) { ArgumentValues = RequestNames, ArgumentDescriptions = DescribeName },
            new TuiCommandModel("view", ViewResponseAsync) { Aliases = ["response"], ArgumentValues = RequestNames, ArgumentDescriptions = DescribeName },
            new TuiCommandModel("json", EditJsonAsync) { ArgumentValues = RequestNames, ArgumentDescriptions = DescribeName },
            new TuiCommandModel("export", ExportRequestAsync) { ArgumentValues = RequestNames, ArgumentDescriptions = DescribeName },
            new TuiCommandModel("refresh", RefreshAsync)
        ];
    }
    private RequestScreenItemModel? SelectedItem => (uint)_selectedIndex.Value < (uint)_visible.Value.Count ? _visible.Value[_selectedIndex.Value] : null;

    private ResponseBodyOptionsModel BodyOptions =>
        new(_settings.ResponseBodyFormat, _settings.ResponseHighlight, _settings.ResponseHighlightLimit);

    public TuiScreen Kind => TuiScreen.Requests;
    public Visual Root { get; }
    public Visual FocusTarget => _list;
    public string? ActiveWorkspaceName { get; private set; }
    public IReadOnlyList<TuiCommandModel> PromptCommands { get; }
    public event Action<TuiCommandResultModel>? NotificationRequested;
    public event Action<TuiExternalActionModel>? ExternalActionRequested;
    public event Action? TransientScreenOpened;
    public event Action? TransientScreenClosed;
    internal event Action<ReferenceModel>? ReferenceRequested;
    internal event Action<TuiScreen, Guid>? LogEntryRequested;
    internal Visual ReferenceFocusTarget => _referencesView.FocusTarget;

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        Guid? selected = SelectedItem?.Id;
        Guid? previousWorkspace = _workspace?.Id;
        _loading.Value = true;
        _loadError.Value = false;
        _displayedId = null;
        _authentication.Value = null;
        _resolvedUrls.Clear();
        _resolvedUrl.Value = null;
        try
        {
            await _state.LoadAsync(cancellationToken);
            _workspace = _state.State.CurrentWorkspace;
            ActiveWorkspaceName = null;
            _items = [];
            _workspaceAuths = [];
            if (_workspace is null)
            {
                _emptyMessage.Value = "No active workspace. Use :workspace to choose one.";
                ApplyFilter(string.Empty);
                return;
            }

            StraumrWorkspace workspace = await _workspaces.GetAsync(_workspace.Id, false, cancellationToken);
            if (workspace.Id != _workspace.Id)
            {
                throw new StraumrException("The active workspace has a mismatched ID; repair it in Workspaces.", StraumrError.CorruptEntry);
            }

            ActiveWorkspaceName = workspace.Name;
            foreach (Guid id in workspace.Requests)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string path = Path.Combine(Path.GetDirectoryName(_workspace.Path)!, $"{id}.jsonc");
                if (!File.Exists(path))
                {
                    continue;
                }

                _items.Add(await LoadItemAsync(id, path, cancellationToken));
            }
            _items = _items.OrderByDescending(item => item.Request?.LastAccessed ?? DateTimeOffset.MinValue)
                .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToList();
            _workspaceAuths = await LoadAuthsAsync(cancellationToken);
            if (previousWorkspace != _workspace.Id)
            {
                selected = null;
                _filter.Clear();
            }
            ApplyFilter(_filter.Text, selected);
        }
        catch (Exception exception) when (IsRecoverable(exception))
        {
            _items = [];
            _loadError.Value = true;
            _emptyMessage.Value = $"Cannot load requests: {exception.Message}\nUse :refresh to retry, or :workspace.";
            ApplyFilter(_filter.Text);
        }
        finally
        {
            _loading.Value = false;
        }
    }

    public async Task UpdateAsync(CancellationToken cancellationToken)
    {
        await _copyFlow.UpdateAsync(cancellationToken);
        if (await _captureFlow.UpdateAsync(cancellationToken))
        {
            await LoadAsync(cancellationToken);
        }

        _presenter.Update();
        _editorView?.Update();
        if (_editorNotice is { } notice)
        {
            _editorNotice = null;
            _editorView?.Report(notice, true);
        }

        if (_responseNotice is { } responseNotice)
        {
            _responseNotice = null;
            if (!_presenter.Report(responseNotice))
            {
                Notify(responseNotice, true);
            }
        }

        await DeletePendingAsync(cancellationToken);
        if (_pendingExport is { } export)
        {
            _pendingExport = null;
            await ExportAsync(export.Id, export.Format, export.IncludeSecrets, cancellationToken);
        }

        if (_pendingSave is { } save)
        {
            _pendingSave = null;
            TuiCommandResultModel result = await save(cancellationToken);
            if (result.IsError)
            {
                _editorView?.Failed(result.Message!);
            }
            else if (_editorView is { } editor)
            {
                if (editor.Saved())
                {
                    NotificationRequested?.Invoke(result);
                }
                else
                {
                    editor.Report(result.Message!, false);
                }
            }
            else
            {
                NotificationRequested?.Invoke(result);
            }
        }
        if (_savePaneLayout)
        {
            _savePaneLayout = false;
            try
            {
                await _state.SaveAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception) when (IsRecoverable(exception))
            {
                NotificationRequested?.Invoke(TuiCommandResultModel.Failed(
                    $"cannot save pane layout: {exception.Message}"));
            }
        }
        if (_pendingSend is { } id)
        {
            _pendingSend = null;
            await SendAsync(id, cancellationToken);
        }
        RefreshLog();
        FollowLog();
        RequestScreenItemModel? item = SelectedItem;
        if (item?.Id == _displayedId)
        {
            return;
        }

        _displayedId = item?.Id;
        if (StraumrStyleService.IsModern && item is { Request: { } selected })
        {
            await LoadSelectionAsync(item, selected, cancellationToken);
            return;
        }

        Uncover();
        _shownItem.Value = item;
        ResetHistory();
        _resolvedUrl.Value = null;
        _referencesView.SetResolving(null);
        _authView.ScrollOffset = 0;
        _authentication.Value = null;
        if (item is null)
        {
            _referencesView.SetMessage("Unavailable.");
            return;
        }

        if (item.Request is not { } request)
        {
            _referencesView.SetMessage("Unavailable.");
            _requestBody.SetBody(null);
            _requestPreview.SetPageText(BodyPage,
                $"{item.Problem}\n\nPress {TuiKeybindHelpers.Hint("Request.Edit")} to repair this request.\n{item.Path}");
            _requestHeaders.SetMessage("Unavailable.");
            _requestPreview.SetPageText(ParamsPage, "Unavailable.");
            _responseBody.SetBody(null);
            _reader?.SetResponse(null);
            _responseSummary.Value = "Unavailable";
            _responseStatus.Value = null;
            _responsePreview.SetPageText(BodyPage, "Repair the request before sending it.");
            _responseHeaders.SetMessage("Unavailable.");
            ShowSent("Unavailable.");
            _responsePreview.SetPageText(NetworkPage, "Unavailable.");
            return;
        }
        SetRequestPreview(request);
        ShowResponse(item.Id, request.Headers);
        _authentication.Value = RequestAuthenticationModel.Loading;
        RequestAuthenticationModel authentication = await RequestAuthenticationModel.LoadAsync(
            request, _workspace!, _auths, _secrets, _variables, cancellationToken);
        if (SelectedItem?.Id == item.Id)
        {
            _authentication.Value = authentication;
            _referencesView.SetReferences(authentication.References, _referencesRequestId != item.Id);
            _referencesRequestId = item.Id;
        }
    }

    private async Task LoadSelectionAsync(RequestScreenItemModel item, StraumrRequest request, CancellationToken cancellationToken)
    {
        long attempt = ++_selectionLoad;
        if (item.Id != _shownItem.Value?.Id)
        {
            CoverAfterDelay(attempt);
        }

        ResolvedUrlModel? url = await ResolveUrlAsync(item.Id, request, cancellationToken);
        if (SelectedItem?.Id != item.Id)
        {
            return;
        }

        IReadOnlyList<StraumrStoredResponse> history = await ReadHistoryAsync(item.Id, cancellationToken);
        if (SelectedItem?.Id != item.Id)
        {
            return;
        }

        RequestAuthenticationModel authentication = await RequestAuthenticationModel.LoadAsync(
            request, _workspace!, _auths, _secrets, _variables, cancellationToken);
        if (SelectedItem?.Id != item.Id)
        {
            return;
        }

        _shownItem.Value = item;
        ResetHistory();
        _referencesView.SetResolving(null);
        _authView.ScrollOffset = 0;
        SetRequestPreview(request);
        ShowResponse(item.Id, request.Headers);
        _resolvedUrl.Value = url;
        ApplyHistory(item.Id, history);
        if (_pendingLogSent is { } logged)
        {
            _pendingLogSent = null;
            ShowLogged(logged);
        }

        _authentication.Value = authentication;
        _referencesView.SetReferences(authentication.References, _referencesRequestId != item.Id);
        _referencesRequestId = item.Id;
        Uncover();
    }

    private void CoverAfterDelay(long attempt)
    {
        if (_list.App is not { } app)
        {
            return;
        }

        _ = Task.Delay(CoverDelay).ContinueWith(_ => app.Post(() =>
        {
            if (attempt == _selectionLoad && _displayedId != _shownItem.Value?.Id)
            {
                _covered.Value = true;
            }
        }), TaskScheduler.Default);
    }

    private void Uncover()
    {
        _selectionLoad++;
        _covered.Value = false;
    }

    private async Task<RequestScreenItemModel> LoadItemAsync(Guid id, string path, CancellationToken cancellationToken)
    {
        try
        {
            StraumrRequest request = await _requests.GetAsync(_workspace!, id, false, cancellationToken);
            string? problem = Validate(request, id);
            if (problem is null && request.LastResponse is { } stored && _workspace is { } workspace)
            {
                _responses.TryAdd((workspace.Id, id), stored.ToResponse());
            }

            return new RequestScreenItemModel(id, path, problem is null ? request : null, problem);
        }
        catch (Exception exception) when (IsRecoverable(exception))
        {
            return new RequestScreenItemModel(id, path, null, exception.Message);
        }
    }

    private async Task<IReadOnlyList<StraumrAuth>> LoadAuthsAsync(CancellationToken cancellationToken)
    {
        try
        {
            return (await _auths.ListAsync(_workspace!, cancellationToken))
                .OrderBy(auth => auth.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch (Exception exception) when (IsRecoverable(exception))
        {
            return [];
        }
    }

    private Visual BuildClassicLayout()
    {
        Visual responsePane = ResourceScreenLayoutHelpers.Pane(_responsePreview.Root);
        JunctionRule responseRule = StraumrSurfaceHelpers.TitledDivider("Response", responsePane);
        Visual responseSummary = new TextBlock(() => _responseSummary.Value)
            .Style(() => _responseFailed.Value ? StraumrStyleService.RedText : StraumrStyleService.MutedBrightText)
            .Trimming(TextTrimming.EndEllipsis);
        responseRule.EndLabel = responseSummary;
        Visual authPane = ResourceScreenLayoutHelpers.Pane(_authView);
        Visual referencesPane = ResourceScreenLayoutHelpers.Pane(_referencesView.Root);
        Visual authColumn = new Grid()
            .Columns(new ColumnDefinition { Width = GridLength.Star() })
            .Rows(
                new RowDefinition { Height = GridLength.Star() },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Star() })
            .Cell(authPane, 0, 0)
            .Cell(StraumrSurfaceHelpers.TitledDivider("Variables & Secrets", referencesPane), 1, 0)
            .Cell(referencesPane, 2, 0)
            .HorizontalAlignment(Align.Stretch)
            .VerticalAlignment(Align.Stretch);
        Visual sections = ResourceScreenLayoutHelpers.StackedSections(_splits,
            ResourceScreenLayoutHelpers.TwoPaneSections(_splits, "Authentication", authColumn,
                "Request", ResourceScreenLayoutHelpers.Pane(_requestPreview.Root), authPane.Owns),
            responseRule, responsePane);
        sections.AddCommand(SendCommand(true));
        Visual listView = ResourceScreenLayoutHelpers.Scrollable(_list);
        return ResourceScreenLayoutHelpers.Create("Requests",
            () => _query.Value.Length == 0 ? _count.Value.ToString() : $"{_matchCount.Value}/{_count.Value}",
            _filter,
            _splits,
            () => _loading.Value ? ResourceScreenLayoutHelpers.Message(new HStack(new Spinner(),
                new TextBlock("Loading requests…").Style(StraumrStyleService.MutedText)).Spacing(1)) : listView,
            BuildHead,
            () => SelectedItem is null ? ResourceScreenLayoutHelpers.EmptySections() : sections);
    }

    private Visual BuildModernLayout()
    {
        _requestPreview.Root.AddCommand(SendCommand(true));
        _requestPreview.Root.AddCommand(EditBodyCommand());
        _responsePreview.Root.AddCommand(SendCommand(true));
        _list.AddCommand(CancelSendCommand());
        _responsePreview.Root.AddCommand(CancelSendCommand());
        _responsePreview.Root.AddCommand(HistoryCommand("Response.Older", "Older", 1));
        _responsePreview.Root.AddCommand(HistoryCommand("Response.Newer", "Newer", -1));
        _responsePreview.Root.AddCommand(new Command
        {
            Id = MarkDiffCommandId,
            LabelMarkup = "Diff base",
            Gesture = TuiKeybindHelpers.Get(MarkDiffCommandId),
            Importance = CommandImportance.Secondary,
            Presentation = CommandPresentation.CommandBar,
            RouteGesture = false,
            IsVisible = _ => CanMarkDiff(),
            CanExecute = _ => CanMarkDiff(),
            Execute = _ => ToggleDiffBase()
        });
        _responsePreview.Root.KeyDown((_, e) =>
        {
            if (!e.Handled && CanMarkDiff() && TuiKeybindHelpers.Matches(MarkDiffCommandId, e))
            {
                ToggleDiffBase();
                e.Handled = true;
            }
        });
        _logList!.ItemActivated += OpenLogEntry;
        TextBlock diffLabel = new TextBlock(DiffLabel).Style(StraumrStyleService.AccentText).Trimming(TextTrimming.EndEllipsis);
        TextBlock asSentLabel = new TextBlock("as sent · edited since").Style(StraumrStyleService.MutedText).Trimming(TextTrimming.EndEllipsis);
        Visual sent = new HStack(new PulseDot(() => _responseStatus.Value ?? StraumrStyleService.MutedText, () => _arrival.Value),
                ResponseSummary())
            .Spacing(1);
        Visual unsent = new HStack(ChromeStatus.DotFor(() => null), ResponseSummary()).Spacing(1);
        Visual listView = new ZStack(
                ResourceScreenLayoutHelpers.Scrollable(_list).MaxHeight(() => _loading.Value ? 0 : int.MaxValue),
                ResourceScreenLayoutHelpers.Message(new HStack(new Spinner(),
                    new TextBlock("Loading requests…").Style(StraumrStyleService.MutedText)).Spacing(1)).IsVisible(() => _loading.Value))
            .HorizontalAlignment(Align.Stretch)
            .VerticalAlignment(Align.Stretch);
        return ModernPanelHelpers.Screen(_zoom,
            ModernPanelHelpers.List("Requests", ListCount, _filter, () => listView) with { Number = PaneNumber("list") },
            new PanelModel(ResourceScreenLayoutHelpers.Scrollable(_logList!), ModernPanelHelpers.Title("Log"))
            {
                TopRight = () => _logCount.Value > 0 ? _logCount.Value.ToString(CultureInfo.InvariantCulture) : null,
                Number = PaneNumber("log")
            },
            _filter, _splits, () => SelectedItem is not null,
            ModernPanelHelpers.Empty(() => "No request selected."),
            new PanelModel(ModernPanelHelpers.Loading(ModernPanelHelpers.Detail(() => _shownItem.Value is { } item ? BuildModernSummary(item) : null,
                    _requestPreview.Root), () => _covered.Value),
                ModernPanelHelpers.Title(_requestPreview.TabStrip!))
            {
                TopRight = ModernPanelHelpers.ShortId(() => SelectedItem?.Id),
                BottomLeft = () => _asSent.Value is null ? null : asSentLabel,
                FocusTarget = () => _requestPreview.FocusTarget,
                Number = PaneNumber("request")
            },
            new PanelModel(ModernPanelHelpers.Loading(_responsePreview.Root, () => _covered.Value), ModernPanelHelpers.Title(_responsePreview.TabStrip!))
            {
                TopRight = HistoryPosition,
                BottomLeft = () => _diffBase.Value is not null ? diffLabel : _responsePreview.SelectedPage == BodyPage ? _reader!.Status() : null,
                BottomRight = () => SelectedItem is { } item && _presenter.IsSending(item.Id)
                    ? _presenter.Progress
                    : _responseStatus.Value is null ? unsent : sent,
                FocusTarget = () => _responsePreview.FocusTarget,
                Number = PaneNumber("response")
            });
    }

    private int PaneNumber(string pane) => _settings.RequestPanes.ToList().IndexOf(pane) + 1;

    private Visual ResponseSummary() =>
        new TextBlock(() => _responseSummary.Value)
            .Style(() => _responseFailed.Value ? StraumrStyleService.RedText : StraumrStyleService.MutedBrightText)
            .Trimming(TextTrimming.EndEllipsis);

    private string ListCount() => _query.Value.Length == 0 ? _count.Value.ToString() : $"{_matchCount.Value}/{_count.Value}";

    private Command EditBodyCommand()
    {
        bool Available() => _requestPreview.SelectedPage == BodyPage && !_requestPreview.Root.IsTyping() && _asSent.Value is null
                            && SelectedItem is { Request.BodyType: BodyType.Json or BodyType.Xml or BodyType.Text or BodyType.Raw };

        return new Command
        {
            Id = EditBodyCommandId,
            LabelMarkup = "Edit body",
            Gesture = TuiKeybindHelpers.Get(EditBodyCommandId),
            Importance = CommandImportance.Primary,
            Presentation = CommandPresentation.CommandBar,
            IsVisible = _ => Available(),
            CanExecute = _ => Available(),
            ConsumesGestureWhenUnavailable = false,
            Execute = _ => TuiKeybindHelpers.Run(EditBodyCommandId, EditBody)
        };
    }

    private void EditBody()
    {
        if (_workspace is not { } workspace || SelectedItem is not { Request: { } request } item)
        {
            return;
        }

        if (!_editor.IsConfigured)
        {
            Notify("edit failed: no default editor is configured", true);
            return;
        }

        ExternalActionRequested?.Invoke(new TuiExternalActionModel(
            token => EditBodyAsync(workspace, item.Id, request.BodyType, token), _requestPreview.FocusTarget));
    }

    private async Task<TuiCommandResultModel> EditBodyAsync(StraumrWorkspaceEntry workspace, Guid id, BodyType type,
        CancellationToken cancellationToken)
    {
        try
        {
            StraumrRequest request = await _requests.GetAsync(workspace, id, false, cancellationToken);
            string body = request.Bodies.GetValueOrDefault(type) ?? string.Empty;
            EditorDocumentModel document = RequestEditingHelpers.BodyEditingDocument(type, body);
            string edited = await _editor.EditAsync(document, RequestEditingHelpers.BodyTypeFileExtension(type),
                cancellationToken);
            if (edited == body || edited == document.Text)
            {
                return TuiCommandResultModel.None;
            }

            StraumrStoredResponse? last = request.LastResponse;
            request.Bodies[type] = edited;
            await _requests.SaveAsync(workspace, request, cancellationToken);
            if (last is not null)
            {
                await _requests.StoreResponseAsync(workspace, id, last, cancellationToken);
            }

            await LoadAsync(cancellationToken);
            ApplyFilter(_filter.Text, id);
            return TuiCommandResultModel.Ok($"updated the body of {SecretFormatting.Display(request.Name)}");
        }
        catch (Exception exception) when (IsRecoverable(exception) || exception is ExternalEditorException)
        {
            return TuiCommandResultModel.Failed($"edit failed: {exception.Message}");
        }
    }

    private void FocusResponse()
    {
        _zoom.Value = new ZoomModel(1, PanelZoomLevel.Full);
        Visual target = _responsePreview.FocusTarget;
        target.App?.Focus(target);
    }

    private Command CancelSendCommand() =>
        new()
        {
            Id = "Response.Cancel",
            LabelMarkup = "Cancel send",
            Gesture = TuiKeybindHelpers.Get("Response.Cancel"),
            Importance = CommandImportance.Primary,
            Presentation = CommandPresentation.CommandBar,
            IsVisible = _ => _sendCancellation is not null,
            CanExecute = _ => _sendCancellation is not null,
            ConsumesGestureWhenUnavailable = false,
            Execute = _ => _sendCancellation?.Cancel()
        };

    private Visual BuildHead()
    {
        if (SelectedItem is not { } item)
        {
            return new TextBlock("No request selected.").Style(StraumrStyleService.MutedText).Trimming(TextTrimming.EndEllipsis);
        }

        return StraumrSurfaceHelpers.Bar(BuildSummary(item), new TextBlock($" {item.Id.ToString()[..8]} ").Style(StraumrStyleService.TokenChip));
    }

    private Visual BuildModernSummary(RequestScreenItemModel item)
    {
        if (item.Request is not { } request)
        {
            return BuildSummary(item);
        }

        if (_asSent.Value is { } asSent)
        {
            request = asSent;
        }

        string display = RequestEditorStateModel.FromRequest(request).GetDisplayUri();
        ResolvedUrlModel? resolved = _resolvedUrl.Value is { } model && model.RequestId == item.Id && _asSent.Value is null ? model : null;
        (string text, StyledRun[] runs) = ReferenceUrlFormatting.Display(display, resolved?.Unresolved ?? []);
        Visual url = new HStack(MethodBlock(request),
                new Paragraph(text).Runs(runs).Wrap(false).Trimming(TextTrimming.EndEllipsis).HorizontalAlignment(Align.Stretch))
            .Spacing(2);
        if (resolved is null || resolved.Url == display)
        {
            return url;
        }

        return new VStack(url,
                new HStack(new TextBlock(new string(' ', request.Method.Method.Length)),
                        new TextBlock(SecretFormatting.Display(resolved.Url)).Style(StraumrStyleService.MutedText)
                            .Trimming(TextTrimming.EndEllipsis).HorizontalAlignment(Align.Stretch))
                    .Spacing(2))
            .HorizontalAlignment(Align.Stretch);
    }

    private static Visual MethodBlock(StraumrRequest request) =>
        new TextBlock(request.Method.Method).Style(HttpMethodFormatting.Style(request.Method)).MinWidth(request.Method.Method.Length);

    private async Task<ResolvedUrlModel?> ResolveUrlAsync(Guid id, StraumrRequest request, CancellationToken cancellationToken)
    {
        if (_resolvedUrls.TryGetValue(id, out ResolvedUrlModel? cached))
        {
            return cached;
        }

        if (_workspace is not { } workspace)
        {
            return null;
        }

        try
        {
            (string url, IReadOnlyList<string> warnings) = await _requests.ResolveDisplayUrlAsync(workspace,
                RequestEditorStateModel.FromRequest(request).GetDisplayUri(), true, cancellationToken);
            return _resolvedUrls[id] = new ResolvedUrlModel(id, url, ReferenceUrlFormatting.Unresolved(warnings));
        }
        catch (Exception exception) when (IsRecoverable(exception) || exception is UriFormatException or InvalidOperationException)
        {
            return null;
        }
    }

    private static Visual BuildSummary(RequestScreenItemModel item) =>
        item.Request is { } request
                ? new HStack(new TextBlock(request.Method.Method).Style(HttpMethodFormatting.Style(request.Method))
                        .MinWidth(request.Method.Method.Length),
                    new TextBlock(SecretFormatting.Display(RequestEditorStateModel.FromRequest(request).GetDisplayUri())).Style(StraumrStyleService.PrimaryText)
                        .Trimming(TextTrimming.EndEllipsis).HorizontalAlignment(Align.Stretch)).Spacing(2)
                : new TextBlock($"{SecretFormatting.Display(item.Name)} · cannot be read").Style(StraumrStyleService.RedText).Trimming(TextTrimming.EndEllipsis);

    private Visual BuildAuthentication()
    {
        if (_authentication.Value is not { } auth)
        {
            return new TextBlock("Unavailable.").Style(StraumrStyleService.MutedText);
        }

        Visual fields = FieldListHelpers.Create(
            ("Source", FieldListHelpers.Wrapped(auth.Source)),
            ("Type", FieldListHelpers.Text(auth.Type)),
            ("Injects", FieldListHelpers.Wrapped(auth.Injects)),
            ("Status", FieldListHelpers.Styled(auth.Status.Text, auth.Status.Style)));
        VStack content = new VStack(fields).Spacing(1).HorizontalAlignment(Align.Stretch);
        if (auth.Problem is { } problem)
        {
            content.Add(FieldListHelpers.Problem(problem));
        }

        return content;
    }

    private void SetRequestPreview(StraumrRequest request)
    {
        _requestBody.SetBody(request.BodyType == BodyType.None ? null : request.Bodies.GetValueOrDefault(request.BodyType),
            HeaderFormatting.ContentType(request.Headers) ?? RequestEditingHelpers.ContentType(request.BodyType));
        _requestHeaders.SetHeaders(HeaderFormatting.Rows(request.Headers));
        _requestPreview.SetPageText(ParamsPage, ContentFormatting.Fields(request.Params, "No parameters."));
    }

    private void ShowResponse(Guid id, IReadOnlyDictionary<string, string> configured)
    {
        _fromLog = false;
        DisplayResponse(LiveResponse(id), configured);
    }

    private StraumrResponse? LiveResponse(Guid id) =>
        _workspace is not null && _responses.TryGetValue((_workspace.Id, id), out StraumrResponse? response) ? response : null;

    private void ResetHistory()
    {
        if (_diffBase.Value is not null && SelectedItem?.Id != _diffRequestId)
        {
            _diffBase.Value = null;
        }

        _history = [];
        _historyIndex.Value = 0;
        _historyCount.Value = 0;
        _fromLog = false;
        _asSent.Value = null;
    }

    private async Task<IReadOnlyList<StraumrStoredResponse>> ReadHistoryAsync(Guid id, CancellationToken cancellationToken)
    {
        if (_workspace is not { } workspace)
        {
            return [];
        }

        try
        {
            return await _requests.GetResponseHistoryAsync(workspace, id, cancellationToken);
        }
        catch (Exception exception) when (IsRecoverable(exception))
        {
            return [];
        }
    }

    private void ApplyHistory(Guid id, IReadOnlyList<StraumrStoredResponse> history)
    {
        _history = history;
        _historyIndex.Value = 0;
        _historyCount.Value = history.Count;
        if (_workspace is { } workspace && history is [{ RequestHeaders: not null } newest, ..]
            && _responses.TryGetValue((workspace.Id, id), out StraumrResponse? cached)
            && cached.Sent == newest.Sent && !cached.RequestHeadersRecorded && SelectedItem is { Request: { } request })
        {
            _responses[(workspace.Id, id)] = newest.ToResponse();
            ShowResponse(id, request.Headers);
        }
    }

    private string? HistoryPosition() =>
        _historyCount.Value > 1 ? $"{_historyIndex.Value + 1}/{_historyCount.Value}" : null;

    private void StepHistory(int delta)
    {
        if (SelectedItem is not { Request: { } request } item || _history.Count < 2)
        {
            return;
        }

        int index = Math.Clamp(_historyIndex.Value + delta, 0, _history.Count - 1);
        if (index == _historyIndex.Value)
        {
            Notify(delta > 0 ? "This is the oldest saved response." : "This is the newest response.", false);
            return;
        }

        ShowHistory(item.Id, request, index);
    }

    private void ShowHistory(Guid id, StraumrRequest request, int index, bool logged = false)
    {
        _historyIndex.Value = index;
        _fromLog = logged;
        DisplayResponse(index == 0 ? LiveResponse(id) : _history[index].ToResponse(), request.Headers);
    }

    private Command HistoryCommand(string id, string label, int delta) => new()
    {
        Id = id,
        LabelMarkup = label,
        Gesture = TuiKeybindHelpers.Get(id),
        Importance = CommandImportance.Secondary,
        Presentation = CommandPresentation.CommandBar,
        IsVisible = _ => _historyCount.Value > 1 && !_responsePreview.Root.IsTyping(),
        CanExecute = _ => _historyCount.Value > 1 && !_responsePreview.Root.IsTyping(),
        ConsumesGestureWhenUnavailable = false,
        Execute = _ => TuiKeybindHelpers.Run(id, () => StepHistory(delta))
    };

    private void DisplayResponse(StraumrResponse? response, IReadOnlyDictionary<string, string> configured)
    {
        _shown = response;
        SyncLog();
        ShowRequestAsSent();
        _responseFailed.Value = false;
        if (response is null)
        {
            _responseBody.SetBody(null);
            _reader?.SetResponse(null);
            _responseSummary.Value = "Not sent";
            _responseStatus.Value = null;
            _responsePreview.SetPageText(BodyPage,
                $"No saved response. Press {TuiKeybindHelpers.Hint("Request.Send")} to send the request.");
            _responseHeaders.SetMessage("No saved response.");
            ShowSent("No saved response.");
            _responsePreview.SetPageText(NetworkPage, "No saved response.");
            return;
        }
        _responseFailed.Value = response.Exception is not null || (int?)response.StatusCode >= 400;
        string status = response.StatusCode is { } code ? $"{(int)code} {response.ReasonPhrase}" : "Send failed";
        long bytes = response.Bytes;
        _responseSummary.Value = $"{status} · {response.Duration.TotalMilliseconds:0} ms · {ContentFormatting.Size(bytes)}";
        string details = $"{status}\nDuration: {response.Duration.TotalMilliseconds:0.##} ms\nSize: {ContentFormatting.Size(bytes)}\nHTTP: {response.HttpVersion}";
        if (response.Sent is { } sent)
        {
            details += $"\nSent: {TimestampFormatting.Relative(sent)}";
        }

        if (response.Warnings.Count > 0)
        {
            details += "\n\nWarnings\n" + string.Join('\n', response.Warnings);
        }

        if (response.Exception is { } exception)
        {
            details += "\n\n" + exception.Message;
        }

        _responsePreview.SetPageText(NetworkPage, details);
        _responseStatus.Value = ChromeStatus.Style(response);
        _responseHeaders.SetHeaders(HeaderFormatting.Rows(response.ResponseHeaders));
        ShowSent(response, configured);
        _responseBody.SetBody(response.Content, HeaderFormatting.ContentType(response.ResponseHeaders));
        _reader?.SetResponse(response);
        if (response.Exception is not null)
        {
            _responsePreview.SetPageText(BodyPage, response.Exception.Message);
        }
        else if (response.BodyOmitted)
        {
            _responsePreview.SetPageText(BodyPage, ContentFormatting.Unsaved(bytes));
        }

        if (_diffBase.Value is { } diffBase && !SameResponse(diffBase, response))
        {
            ShowDiff(diffBase, response);
        }
    }

    private void ShowDiff(StraumrResponse diffBase, StraumrResponse response)
    {
        _reader?.SetResponse(null);
        _responseBody.SetBody(null);
        string before = Beautified(diffBase);
        string after = Beautified(response);
        bool oversized = Math.Max(before.Length, after.Length) > _settings.ResponseHighlightLimit;
        _responsePreview.SetPageText(BodyPage, oversized
            ? $"These bodies are over the {ContentFormatting.Size(_settings.ResponseHighlightLimit)} highlight limit, so they are not diffed."
            : before == after
                ? "The bodies are identical."
                : LineDiff.Text(before, after));
        _responsePreview.SetPageHighlighter(BodyPage, oversized || before == after ? null : LineDiff.Highlight);
        _responseHeaders.SetDiff(LineDiff.Headers(HeaderFormatting.Rows(diffBase.ResponseHeaders), HeaderFormatting.Rows(response.ResponseHeaders)));
    }

    private static string Beautified(StraumrResponse response)
    {
        string body = response.Content ?? string.Empty;
        ContentLanguage language = ContentFormatHelpers.Detect(HeaderFormatting.ContentType(response.ResponseHeaders), body);
        return ContentFormatHelpers.TryFormat(language, body, true, out string? formatted) ? formatted : body;
    }

    private static bool SameResponse(StraumrResponse first, StraumrResponse second) =>
        ReferenceEquals(first, second) || first.Sent is { } sent && sent == second.Sent;

    private bool CanMarkDiff() => (_shown is not null || _diffBase.Value is not null) && !_responsePreview.Root.IsTyping();

    private void ToggleDiffBase()
    {
        if (_diffBase.Value is not null)
        {
            _diffBase.Value = null;
            if (SelectedItem is { Request: { } request })
            {
                DisplayResponse(_shown, request.Headers);
            }

            Notify("Diff cleared", false);
            return;
        }

        if (_shown is not { } shown)
        {
            return;
        }

        _diffBase.Value = shown;
        _diffRequestId = SelectedItem?.Id;
        Notify(_historyCount.Value > 1
            ? $"Marked the diff base; step with {TuiKeybindHelpers.Hint("Response.Older")} and {TuiKeybindHelpers.Hint("Response.Newer")} to compare"
            : "Marked the diff base; send the request again to compare", false);
    }

    private string DiffLabel() =>
        _diffBase.Value is { } diffBase
            ? $"diff base {(diffBase.Sent is { } sent ? sent.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture) : "response")} · {TuiKeybindHelpers.Hint(MarkDiffCommandId)} clear"
            : string.Empty;

    private void RefreshLog()
    {
        if (_logList is null || _log.Version == _logVersion && _workspace?.Id == _logWorkspace)
        {
            return;
        }

        _logVersion = _log.Version;
        _logWorkspace = _workspace?.Id;
        long? selected = (uint)_logList.SelectedIndex < (uint)_logEntries.Count ? _logEntries[_logList.SelectedIndex].Key : null;
        _logEntries = _log.Entries.Where(entry => entry.Workspace == _workspace?.Id).ToList();
        _logCount.Value = _logEntries.Count;
        _logList.SetRows(_logEntries.Select(LogRow));
        int index = selected is { } key ? _logEntries.FindIndex(entry => entry.Key == key) : -1;
        _logList.SelectedIndex = Math.Max(index, 0);
        SyncLog();
    }

    private void ShowSent(string message)
    {
        if (StraumrStyleService.IsModern)
        {
            _responsePreview.SetPageText(SentPage, message);
        }
        else
        {
            _sentHeaders.SetMessage(message);
        }
    }

    private void ShowSent(StraumrResponse response, IReadOnlyDictionary<string, string> configured)
    {
        if (StraumrStyleService.IsModern)
        {
            _responsePreview.SetPageText(SentPage, HeaderFormatting.SentRequest(response, configured));
            return;
        }

        _sentHeaders.SetHeaders(HeaderFormatting.Sent(response.RequestHeaders, configured),
            response.RequestHeadersRecorded ? HeaderFormatting.NoneSent : HeaderFormatting.NotRecorded);
    }

    private void ShowRequestAsSent()
    {
        if (SelectedItem?.Request is not { } current)
        {
            _asSent.Value = null;
            return;
        }

        StraumrRequest? sent = (_fromLog || _historyIndex.Value > 0)
                               && _shown is { RequestSnapshot: { } snapshot, RequestFingerprint: { } fingerprint }
                               && fingerprint != RequestFingerprintHelpers.Compute(current)
            ? snapshot.ToRequest(current)
            : null;
        if (sent is null && _asSent.Value is null)
        {
            return;
        }

        _asSent.Value = sent;
        SetRequestPreview(sent ?? current);
    }

    private void SyncLog()
    {
        if (_logList is null || _logList.Owns() || _logEntries.Count == 0)
        {
            return;
        }

        int index = LoggedIndex();
        if (index < 0)
        {
            _logList.ClearSelection();
            _logFollowed = null;
            return;
        }

        _logList.SelectedIndex = index;
        _logFollowed = _logEntries[index].Key;
    }

    private int LoggedIndex()
    {
        if (SelectedItem is not { Request: { } request } item)
        {
            return -1;
        }

        if (_sendingId == item.Id)
        {
            return _logEntries.FindIndex(entry => entry.Kind == SendLogKind.Request && entry.Id == item.Id);
        }

        if ((_fromLog || _historyIndex.Value > 0) && _shown is { Sent: { } sent })
        {
            return _logEntries.FindIndex(entry => entry.Kind == SendLogKind.Request && entry.Id == item.Id && entry.Sent == sent);
        }

        string fingerprint = RequestFingerprintHelpers.Compute(request);
        return _logEntries.FindIndex(entry => entry.Kind == SendLogKind.Request && entry.Id == item.Id && entry.Fingerprint == fingerprint);
    }

    private static ResourceRowModel LogRow(SendLogEntryModel entry) =>
        new(SecretFormatting.Display(entry.Name),
            LeadingToken: entry.Method is { } method
                ? new ResourceTokenModel(method, HttpMethodFormatting.Style(new HttpMethod(method)))
                : new ResourceTokenModel(entry.Kind == SendLogKind.Auth ? "AUTH" : "VAR", StraumrStyleService.MutedText),
            TrailingToken: entry.InFlight ? null : LogStatus(entry),
            InFlight: entry.InFlight,
            Prefix: new ResourceTokenModel(entry.Started.ToString("HH:mm", CultureInfo.InvariantCulture), StraumrStyleService.MutedText));

    private static ResourceTokenModel LogStatus(SendLogEntryModel entry)
    {
        string result = entry.Status is { } code ? code.ToString(CultureInfo.InvariantCulture) : entry.Failed ? entry.Note ?? "failed" : "ok";
        TextBlockStyle style = entry.Status is { } status ? ChromeStatus.Style(status) :
            entry.Failed ? StraumrStyleService.RedText : StraumrStyleService.GreenText;
        string duration = entry.Duration is not { } elapsed ? string.Empty :
            elapsed.TotalSeconds < 1 ? $" · {elapsed.TotalMilliseconds:0} ms" : $" · {elapsed.TotalSeconds:0.0} s";
        return new ResourceTokenModel($"{ChromeStatus.Dot} {result}{duration}", style);
    }

    private void FollowLog()
    {
        if (_logList is null || !_logList.Owns())
        {
            return;
        }

        int index = _logList.SelectedIndex;
        if ((uint)index >= (uint)_logEntries.Count || _logEntries[index].Key == _logFollowed)
        {
            return;
        }

        _logFollowed = _logEntries[index].Key;
        if (_logEntries[index].Kind == SendLogKind.Request)
        {
            OpenLogEntry(index, true);
        }
    }

    private void OpenLogEntry(int index) => OpenLogEntry(index, false);

    private void OpenLogEntry(int index, bool quiet)
    {
        if ((uint)index >= (uint)_logEntries.Count)
        {
            return;
        }

        SendLogEntryModel entry = _logEntries[index];
        if (entry.Kind != SendLogKind.Request)
        {
            LogEntryRequested?.Invoke(entry.Kind == SendLogKind.Auth ? TuiScreen.Auths : TuiScreen.Variables, entry.Id);
            return;
        }

        if (_items.Find(item => item.Id == entry.Id) is not { } item)
        {
            if (!quiet)
            {
                Notify($"{SecretFormatting.Display(entry.Name)} no longer exists", true);
            }

            return;
        }

        if (!_visible.Value.Contains(item))
        {
            _filter.Clear();
        }

        bool shown = _displayedId == item.Id && _shownItem.Value?.Id == item.Id;
        _selectedIndex.Value = _visible.Value.IndexOf(item);
        if (entry.Sent is not { } sent)
        {
            return;
        }

        if (shown)
        {
            ShowLogged(sent);
        }
        else
        {
            _pendingLogSent = sent;
        }
    }

    private void ShowLogged(DateTimeOffset sent)
    {
        if (SelectedItem is not { Request: { } request } item)
        {
            return;
        }

        int index = HistoryIndexOf(sent);
        if (index >= 0)
        {
            ShowHistory(item.Id, request, index, true);
            return;
        }

        if (_workspace is { } workspace && _responses.TryGetValue((workspace.Id, item.Id), out StraumrResponse? live) && live.Sent == sent)
        {
            ShowHistory(item.Id, request, 0, true);
            return;
        }

        Notify("That response is no longer in the history.", false);
    }

    private int HistoryIndexOf(DateTimeOffset sent)
    {
        for (int index = 0; index < _history.Count; index++)
        {
            if (_history[index].Sent == sent)
            {
                return index;
            }
        }

        return -1;
    }

    private void ApplyFilter(string query) => ApplyFilter(query, SelectedItem?.Id);

    private void ApplyFilter(string query, Guid? selected)
    {
        _query.Value = query.Trim();
        _count.Value = _items.Count;
        _visible.Value = _items.Where(item => _query.Value.Length == 0 || item.Name.Contains(_query.Value, StringComparison.OrdinalIgnoreCase) ||
                                              item.Request is { } request && (request.Uri.Contains(_query.Value, StringComparison.OrdinalIgnoreCase) ||
                                                                              request.Method.Method.Contains(_query.Value, StringComparison.OrdinalIgnoreCase))).ToList();
        _matchCount.Value = _visible.Value.Count;
        _list.SetRows(_visible.Value.Select(item => new ResourceRowModel(SecretFormatting.Display(item.Name), IsBroken: item.IsBroken,
            LeadingToken: item.Request is { } request ? new ResourceTokenModel(request.Method.Method,
                HttpMethodFormatting.Style(request.Method), request.Method == HttpMethod.Delete ? StraumrStyleService.RedBrightText : null) : null,
            TrailingToken: StraumrStyleService.IsModern && _workspace is { } workspace && _responses.TryGetValue((workspace.Id, item.Id), out StraumrResponse? response)
                ? ChromeStatus.Token(response)
                : null,
            InFlight: _presenter.IsSending(item.Id))));
        int index = selected is { } id ? _visible.Value.FindIndex(item => item.Id == id) : -1;
        _selectedIndex.Value = index >= 0 ? index : _visible.Value.Count > 0 ? 0 : -1;
        if (!_loadError.Value && _workspace is not null)
        {
            _emptyMessage.Value = _query.Value.Length > 0 ? "No requests match this filter." : "No requests in this workspace.";
        }
    }

    public IEnumerable<TuiFinderItemModel> FinderItems() =>
        _items.Select(item => new TuiFinderItemModel(TuiScreen.Requests, item.Id, item.Name, Describe(item)));

    private string? DescribeName(string name) =>
        _items.FirstOrDefault(item => !item.IsBroken && item.Name.Equals(name, StringComparison.Ordinal)) is { } item
            ? Describe(item)
            : null;

    private static string? Describe(RequestScreenItemModel item) =>
        item.Request is { } request
            ? $"{request.Method.Method} {SecretFormatting.Display(UrlFormatting.Path(request.Uri))}"
            : null;

    private IEnumerable<string> RequestNames() => _items.Where(item => !item.IsBroken).Select(item => item.Name);

    private Task<TuiCommandResultModel> SelectRequestAsync(string argument, CancellationToken cancellationToken)
    {
        if (_workspace is null)
        {
            return Task.FromResult(TuiCommandResultModel.NoWorkspace);
        }

        if (!TuiCommandArgumentHelpers.TryParseSingle(argument, out string name, out string? error))
        {
            return Task.FromResult(TuiCommandResultModel.Failed(error!));
        }

        if (name.Length == 0)
        {
            return Task.FromResult(TuiCommandResultModel.Failed("usage: select <name>"));
        }

        return Task.FromResult(SelectRequest(name));
    }

    private TuiCommandResultModel OnSelected(string argument, Func<RequestScreenItemModel, TuiCommandResultModel> action)
    {
        if (_workspace is null)
        {
            return TuiCommandResultModel.NoWorkspace;
        }

        if (!TuiCommandArgumentHelpers.TryParseSingle(argument, out string name, out string? error))
        {
            return TuiCommandResultModel.Failed(error!);
        }

        if (name.Length > 0)
        {
            TuiCommandResultModel selection = SelectRequest(name);
            if (selection.IsError)
            {
                return selection;
            }
        }

        return SelectedItem is { } item ? action(item) : TuiCommandResultModel.Failed("no request selected");
    }

    private Task<TuiCommandResultModel> CreateRequestAsync(string argument, CancellationToken cancellationToken)
    {
        if (_workspace is null)
        {
            return Task.FromResult(TuiCommandResultModel.NoWorkspace);
        }

        return Task.FromResult(argument.Length > 0
            ? TuiCommandResultModel.Failed("usage: create")
            : OpenEditorFor(null, false));
    }

    private Task<TuiCommandResultModel> EditRequestAsync(string argument, CancellationToken cancellationToken) =>
        Task.FromResult(OnSelected(argument, item => item.IsBroken
            ? EditAsJson(item)
            : OpenEditorFor(item, false)));

    private Task<TuiCommandResultModel> CopyRequestAsync(string argument, CancellationToken cancellationToken) =>
        Task.FromResult(OnSelected(argument, item => item.IsBroken
            ? TuiCommandResultModel.Failed($"cannot copy {item.Name}: the request cannot be read")
            : OpenEditorFor(item, true)));

    private Task<TuiCommandResultModel> DeleteRequestAsync(string argument, CancellationToken cancellationToken) =>
        Task.FromResult(OnSelected(argument, _ =>
        {
            ShowDeleteDialog();
            return TuiCommandResultModel.None;
        }));

    private Task<TuiCommandResultModel> ViewResponseAsync(string argument, CancellationToken cancellationToken) =>
        Task.FromResult(OnSelected(argument, item =>
        {
            if (_workspace is not { } workspace || !_responses.ContainsKey((workspace.Id, item.Id)))
            {
                return TuiCommandResultModel.Failed($"{item.Name} has no response yet; send it first");
            }

            OpenResponse();
            return TuiCommandResultModel.None;
        }));

    private TuiCommandResultModel OpenEditorFor(RequestScreenItemModel? source, bool copy)
    {
        if (_editorView is not null)
        {
            return TuiCommandResultModel.Failed("the request editor is already open");
        }

        OpenEditor(source, copy);
        return TuiCommandResultModel.None;
    }

    private TuiCommandResultModel SelectRequest(string name)
    {
        List<RequestScreenItemModel> matches = _items.FindAll(item =>
            item.Name.Equals(name, StringComparison.OrdinalIgnoreCase) ||
            item.Id.ToString().Equals(name, StringComparison.OrdinalIgnoreCase));
        if (matches.Count == 0)
        {
            matches = _items.FindAll(item => item.Name.StartsWith(name, StringComparison.OrdinalIgnoreCase) ||
                                             item.Id.ToString().StartsWith(name, StringComparison.OrdinalIgnoreCase));
        }

        if (matches.Count != 1)
        {
            return TuiCommandResultModel.Failed(matches.Count == 0 ? $"no request matches {name}" :
                $"{name} matches {string.Join(", ", matches.Select(item => item.Name))}");
        }

        _filter.Clear();
        _selectedIndex.Value = _visible.Value.IndexOf(matches[0]);
        return TuiCommandResultModel.None;
    }

    private Task<TuiCommandResultModel> ExportRequestAsync(string argument, CancellationToken cancellationToken) =>
        Task.FromResult(OnSelected(argument, item =>
        {
            if (item.Request is not { } request)
            {
                return TuiCommandResultModel.Failed($"cannot export {item.Name}: the request cannot be read");
            }

            ShowExportDialog(item, request);
            return TuiCommandResultModel.None;
        }));

    private Task<TuiCommandResultModel> EditJsonAsync(string argument, CancellationToken cancellationToken) =>
        Task.FromResult(OnSelected(argument, EditAsJson));

    private async Task<TuiCommandResultModel> RefreshAsync(string argument, CancellationToken cancellationToken)
    {
        if (argument.Length > 0)
        {
            return TuiCommandResultModel.Failed("usage: refresh");
        }

        if (_workspace is null)
        {
            return TuiCommandResultModel.NoWorkspace;
        }

        await LoadAsync(cancellationToken);
        return _loadError.Value ? TuiCommandResultModel.Failed(_emptyMessage.Value) :
            TuiCommandResultModel.Ok($"reloaded {CountFormatting.Label(_items.Count, "request")}");
    }

    private Task<TuiCommandResultModel> SendRequestAsync(string argument, CancellationToken cancellationToken) =>
        Task.FromResult(OnSelected(argument, item =>
        {
            if (item.Request is not { } request)
            {
                return TuiCommandResultModel.Failed($"cannot send {item.Name}: the request cannot be read");
            }

            if (_sendCancellation is not null)
            {
                return TuiCommandResultModel.Failed("a request is already being sent");
            }

            QueueSend(item.Id);
            _presenter.Sending(item.Id, request, () => _list.App?.Focus(_list));
            return TuiCommandResultModel.None;
        }));

    private void QueueSend()
    {
        if (SelectedItem is not { IsBroken: false } item || _sendCancellation is not null)
        {
            return;
        }

        QueueSend(item.Id);
        _presenter.Sending(item.Id, item.Request!, () => _list.App?.Focus(_list));
    }

    private void OpenResponse()
    {
        if (_workspace is not { } workspace || SelectedItem is not { Request: { } request } item ||
            !_responses.TryGetValue((workspace.Id, item.Id), out StraumrResponse? response))
        {
            return;
        }

        _presenter.Open(item.Id, request, response,
            () => _responsePreview.FocusTarget.App?.Focus(_responsePreview.FocusTarget));
    }

    private void QueueSend(Guid id)
    {
        _sendCancellation = new CancellationTokenSource();
        _pendingSend = id;
    }

    private async Task SendAsync(Guid id, CancellationToken cancellationToken)
    {
        if (_workspace is not { } workspace || _sendCancellation is null)
        {
            return;
        }

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _sendCancellation.Token);
        long? logged = null;
        try
        {
            StraumrRequest request = await _requests.GetAsync(workspace, id, false, linked.Token);
            if (Validate(request, id) is { } problem)
            {
                throw new StraumrException(problem, StraumrError.CorruptEntry);
            }

            logged = _log.Begin(SendLogKind.Request, workspace.Id, id, request.Name, request.Method.Method);
            RefreshLog();
            _sendingId = id;
            _sendProgress?.Reset();
            StraumrResponse response = await _requests.SendAsync(workspace, request, cancellationToken: linked.Token, progress: _sendProgress);
            _log.Complete(logged.Value, (int?)response.StatusCode, response.Exception is not null, null, response.Duration, response.Sent,
                response.RequestFingerprint);
            logged = null;
            _responses[(workspace.Id, id)] = response;
            _presenter.Complete(response);
            _arrival.Value = Guid.NewGuid().ToString();
            if (StraumrStyleService.IsModern)
            {
                ApplyFilter(_filter.Text);
            }
            _displayedId = null;
            await StoreResponseAsync(workspace, id, response, cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && _sendCancellation.IsCancellationRequested)
        {
            CompleteLogged(logged, "cancelled");
            _presenter.Fail("Request cancelled");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            CompleteLogged(logged, "timed out");
            _presenter.Fail("Request timed out");
        }
        catch (Exception exception) when (IsRecoverable(exception) || exception is HttpRequestException or UriFormatException or InvalidOperationException)
        {
            CompleteLogged(logged, "failed");
            _presenter.Fail("Send failed", exception.Message);
        }
        finally
        {
            _sendingId = null;
            _sendProgress?.Reset();
            RefreshLog();
            _sendCancellation.Dispose();
            _sendCancellation = null;
        }
    }

    private void CompleteLogged(long? logged, string note)
    {
        if (logged is { } key)
        {
            _log.Complete(key, failed: true, note: note);
        }
    }

    private async Task StoreResponseAsync(StraumrWorkspaceEntry workspace, Guid id, StraumrResponse response,
        CancellationToken cancellationToken)
    {
        int limit = _settings.ResponseStoreLimit;
        try
        {
            await _requests.StoreResponseAsync(workspace, id,
                limit <= 0 ? null : response.ToStored(limit), cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception) when (IsRecoverable(exception))
        {
            NotificationRequested?.Invoke(TuiCommandResultModel.Failed(
                $"cannot save the response: {exception.Message}"));
        }
    }

    private void OpenEditor(RequestScreenItemModel? source, bool copy)
    {
        if (_workspace is null || _editorView is not null)
        {
            return;
        }

        bool isNew = source is null || copy;
        RequestEditorStateModel state = source?.Request is { } request
            ? RequestEditorStateModel.FromRequest(request)
            : RequestEditorStateModel.CreateNew();
        if (isNew && source is not null)
        {
            state.Name = string.Empty;
        }

        _editingId = isNew ? null : source!.Id;
        string? sourceName = isNew && source is not null ? source.Name : null;
        var editor = new RequestEditor(state, _workspaceAuths, ActiveWorkspaceName, isNew,
            () => _pendingSave = token => SaveEditAsync(state, token),
            () =>
            {
                _editorView = null;
                _editingId = null;
                _list.App?.Focus(_list);
                TransientScreenClosed?.Invoke();
            },
            EditContentExternally,
            sourceName);
        _editorView = editor;
        editor.Show();
        TransientScreenOpened?.Invoke();
    }

    private void ShowCopyToWorkspace()
    {
        if (SelectedItem is { } item)
        {
            NotifyIfFailed(CopyToWorkspace(item));
        }
    }
    private TuiCommandResultModel CopyToWorkspace(RequestScreenItemModel item)
    {
        if (_workspace is not { } source)
        {
            return TuiCommandResultModel.NoWorkspace;
        }
        if (item.IsBroken)
        {
            return TuiCommandResultModel.Failed("Repair this request before copying it.");
        }
        _copyFlow.BeginRequest(source, item.Id, item.Name);
        return TuiCommandResultModel.None;
    }
    private void ShowDeleteDialog()
    {
        if (SelectedItem is not { } item)
        {
            return;
        }

        new ConfirmDialog(
            "Delete request",
            $"Delete {SecretFormatting.Display(item.Name)}?",
            "The request will be permanently deleted.",
            "Delete",
            true,
            () => _pendingDeleteId = item.Id).Show();
    }

    private void ShowExportDialog()
    {
        if (SelectedItem is { Request: { } request } item)
        {
            ShowExportDialog(item, request);
        }
    }

    private void ShowExportDialog(RequestScreenItemModel item, StraumrRequest request) =>
        new ChoicePickerDialog("export format", [.. RequestExportHelpers.Formats.Select(RequestExportHelpers.Label)], 0, index =>
        {
            RequestExportFormat format = RequestExportHelpers.Formats[index];
            if (!RequestExportHelpers.ReferencesSecrets(request))
            {
                _pendingExport = (item.Id, format, false);
                return;
            }

            new ConfirmDialog(
                "Export request",
                $"Include secrets in the {RequestExportHelpers.Label(format)} command?",
                $"{item.Name} uses secrets or auth credentials. Leave them out to export {{{{secret:…}}}} and {{{{auth:…}}}} placeholders instead.",
                "Include",
                false,
                () => _pendingExport = (item.Id, format, true),
                alternateLabel: "Leave out",
                alternate: () => _pendingExport = (item.Id, format, false)).Show();
        }).Show();

    private async Task ExportAsync(Guid id, RequestExportFormat format, bool includeSecrets, CancellationToken cancellationToken)
    {
        if (_workspace is not { } workspace)
        {
            return;
        }

        try
        {
            StraumrRequest request = await _requests.GetAsync(workspace, id, false, cancellationToken);
            RequestExportModel export = await _requests.ExportAsync(workspace, request, format, includeSecrets, cancellationToken);
            if (_list.App?.Terminal.Clipboard.TrySetText(export.Command) == true)
            {
                string warning = export.Warnings.Count switch
                {
                    0 => string.Empty,
                    1 => $"; {export.Warnings[0]}",
                    _ => $"; {export.Warnings[0]} (+{export.Warnings.Count - 1} more)"
                };
                Notify($"copied {request.Name} as a {RequestExportHelpers.Label(format)} command{warning}", false);
                return;
            }

            if (!_editor.IsConfigured)
            {
                Notify("the clipboard is unavailable in this terminal and no default editor is configured; set EDITOR to open the export", true);
                return;
            }

            ExternalActionRequested?.Invoke(new TuiExternalActionModel(async token =>
            {
                try
                {
                    await _editor.ViewAsync(export.Command, RequestExportHelpers.Extension(format), token);
                    return TuiCommandResultModel.None;
                }
                catch (Exception exception) when (IsRecoverable(exception) || exception is ExternalEditorException)
                {
                    return TuiCommandResultModel.Failed($"open failed: {exception.Message}");
                }
            }, _list));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception) when (IsRecoverable(exception) || exception is InvalidOperationException or NotSupportedException)
        {
            Notify($"export failed: {exception.Message}", true);
        }
    }

    private async Task DeletePendingAsync(CancellationToken cancellationToken)
    {
        if (_pendingDeleteId is not { } id || _workspace is not { } workspace)
        {
            return;
        }

        _pendingDeleteId = null;
        if (_items.Find(candidate => candidate.Id == id) is not { } item)
        {
            return;
        }

        int index = _selectedIndex.Value;
        try
        {
            await _requests.DeleteAsync(workspace, id, cancellationToken);
            _responses.Remove((workspace.Id, id));
            await LoadAsync(cancellationToken);
            ApplyFilter(_filter.Text, null);
            if (_visible.Value.Count > 0)
            {
                _selectedIndex.Value = Math.Clamp(index, 0, _visible.Value.Count - 1);
            }

            NotificationRequested?.Invoke(TuiCommandResultModel.Ok($"deleted request {item.Name}"));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception) when (IsRecoverable(exception))
        {
            NotificationRequested?.Invoke(TuiCommandResultModel.Failed($"delete failed: {exception.Message}"));
        }
    }

    private void OpenReaderBody()
    {
        if (_shown is { Content: { Length: > 0 } body } response)
        {
            ViewBodyExternally(body, ContentFormatHelpers.FileExtension(
                ContentFormatHelpers.Detect(HeaderFormatting.ContentType(response.ResponseHeaders), body)));
        }
    }

    private void BeginCapture(ResponseQueryModel query)
    {
        if (_workspace is { } workspace && SelectedItem is { IsBroken: false } item)
        {
            _captureFlow.Begin(workspace, item.Id, query);
        }
    }

    private void ViewBodyExternally(string body, string extension)
    {
        if (!_editor.IsConfigured)
        {
            _responseNotice = "no default editor is configured; set EDITOR to open the body";
            return;
        }

        _presenter.Suspend();
        ExternalActionRequested?.Invoke(new TuiExternalActionModel(async token =>
        {
            try
            {
                await _editor.ViewAsync(body, extension, token);
            }
            catch (Exception exception) when (IsRecoverable(exception) || exception is ExternalEditorException)
            {
                _responseNotice = $"open failed: {exception.Message}";
            }

            return TuiCommandResultModel.None;
        }, _presenter.IsOpen ? _list : _responsePreview.FocusTarget));
    }

    private void EditContentExternally(ExternalContentEditModel edit)
    {
        if (_editorView is not { } view)
        {
            return;
        }

        if (!_editor.IsConfigured)
        {
            view.Report("no default editor is configured; set EDITOR to edit request content", true);
            return;
        }

        view.Suspend();
        ExternalActionRequested?.Invoke(new TuiExternalActionModel(async token =>
        {
            try
            {
                edit.Apply(await _editor.EditAsync(edit.Document, edit.Extension, token));
            }
            catch (Exception exception) when (IsRecoverable(exception) || exception is ExternalEditorException)
            {
                _editorNotice = $"edit failed: {exception.Message}";
            }

            return TuiCommandResultModel.None;
        }, _list));
    }

    private async Task<TuiCommandResultModel> SaveEditAsync(
        RequestEditorStateModel state, CancellationToken cancellationToken)
    {
        if (_workspace is not { } workspace)
        {
            return TuiCommandResultModel.Failed("no active workspace");
        }

        try
        {
            StraumrRequest saved;
            bool created = _editingId is null;
            if (_editingId is { } id)
            {
                StraumrRequest existing = await _requests.GetAsync(workspace, id, false, cancellationToken);
                state.ApplyTo(existing);
                saved = await _requests.SaveAsync(workspace, existing, cancellationToken);
                _responses.Remove((workspace.Id, id));
            }
            else
            {
                saved = await _requests.CreateAsync(workspace, state.ToRequest(), cancellationToken);
                _editingId = saved.Id;
            }

            await LoadAsync(cancellationToken);
            ApplyFilter(_filter.Text, saved.Id);
            return TuiCommandResultModel.Ok(created
                ? $"created request {saved.Name}"
                : $"updated request {saved.Name}");
        }
        catch (Exception exception) when (IsRecoverable(exception))
        {
            return TuiCommandResultModel.Failed(exception.Message);
        }
    }

    private void RequestEdit()
    {
        if (SelectedItem is not { } item)
        {
            return;
        }

        if (!item.IsBroken)
        {
            OpenEditor(item, false);
            return;
        }

        NotifyIfFailed(EditAsJson(item));
    }

    private TuiCommandResultModel EditAsJson(RequestScreenItemModel item)
    {
        if (_workspace is not { } workspace)
        {
            return TuiCommandResultModel.NoWorkspace;
        }

        if (!_editor.IsConfigured)
        {
            return TuiCommandResultModel.Failed("edit failed: no default editor is configured");
        }

        ExternalActionRequested?.Invoke(new TuiExternalActionModel(token => EditAsync(workspace, item, token), _list));
        return TuiCommandResultModel.None;
    }

    private void Notify(string message, bool failed) => NotificationRequested?.Invoke(
        failed ? TuiCommandResultModel.Failed(message) : TuiCommandResultModel.Ok(message));

    private void NotifyIfFailed(TuiCommandResultModel result)
    {
        if (result.IsError)
        {
            NotificationRequested?.Invoke(result);
        }
    }

    private async Task<TuiCommandResultModel> EditAsync(StraumrWorkspaceEntry workspace, RequestScreenItemModel item, CancellationToken cancellationToken)
    {
        try
        {
            string edited = await _editor.EditJsonAsync(await File.ReadAllTextAsync(item.Path, cancellationToken), cancellationToken);
            StraumrRequest? request = null;
            try { request = JsonSerializer.Deserialize(edited, StraumrJsonContext.Default.StraumrRequest); }
            catch (JsonException) { }
            string? problem = Validate(request, item.Id);
            if (problem is not null)
            {
                await File.WriteAllTextAsync(item.Path, edited, cancellationToken);
            }
            else
            {
                _files.CarryCommentsFrom(item.Path, edited);
                await _requests.SaveAsync(workspace, request!, cancellationToken);
            }
            _responses.Remove((workspace.Id, item.Id));
            await LoadAsync(cancellationToken);
            ApplyFilter(_filter.Text, item.Id);
            return problem is null ? TuiCommandResultModel.Ok($"updated request {request!.Name}") :
                TuiCommandResultModel.Failed($"saved the edit, but {problem}; press {TuiKeybindHelpers.Hint("Request.Edit")} to repair it");
        }
        catch (Exception exception) when (IsRecoverable(exception) || exception is ExternalEditorException)
        {
            return TuiCommandResultModel.Failed($"edit failed: {exception.Message}");
        }
    }

    private static string? Validate(StraumrRequest? request, Guid id) => request switch
    {
        null => "the file is not a valid request",
        not null when request.Id != id => "the request ID does not match its file",
        not null when string.IsNullOrWhiteSpace(request.Name) => "the request name is missing",
        not null when request.Name.Contains('"') => "the request name contains a double quote",
        not null when string.IsNullOrWhiteSpace(request.Uri) => "the request URL is missing",
        { Method: null } => "the HTTP method is missing",
        { Params: null } or { Headers: null } or { Bodies: null } => "a request collection is null",
        _ => null
    };

    internal static bool IsRecoverable(Exception exception) =>
        exception is StraumrException or IOException or UnauthorizedAccessException or JsonException;

    private static IEnumerable<Command> ControlCommands(
        string id, string label, Action execute, Func<bool> available)
    {
        yield return ControlCommand(id, label,
            CommandPresentation.CommandBar, execute, available);
        yield return ControlCommand($"{id}.Letter", label,
            CommandPresentation.None, execute, available);
    }

    private static Command ControlCommand(string id, string label,
        CommandPresentation presentation, Action execute, Func<bool> available) => new()
    {
        Id = id,
        LabelMarkup = label,
        Gesture = TuiKeybindHelpers.Get(id),
        Importance = CommandImportance.Secondary,
        Presentation = presentation,
        IsVisible = _ => available(),
        CanExecute = _ => available(),
        ConsumesGestureWhenUnavailable = false,
        Execute = _ => execute()
    };

    private Command SendCommand(bool overPanes = false) =>
        ActionCommand("Send", QueueSend, () => SelectedItem is { IsBroken: false } && !(overPanes && Root.IsTyping()),
            consumes: !overPanes);

    private static Command ActionCommand(string label, Action execute, Func<bool> available,
        CommandPresentation presentation = CommandPresentation.CommandBar, bool consumes = true) => new()
    {
        Id = $"Request.{label}",
        LabelMarkup = label,
        Gesture = TuiKeybindHelpers.Get($"Request.{label}"),
        Importance = CommandImportance.Primary,
        Presentation = presentation,
        IsVisible = _ => available(),
        CanExecute = _ => available(),
        ConsumesGestureWhenUnavailable = consumes,
        Execute = _ => TuiKeybindHelpers.Run($"Request.{label}", execute)
    };

    private void QueuePaneLayoutSave()
    {
        _state.State.PaneLayouts[PaneLayoutKey] = new StraumrPaneLayout
        {
            Panels = _splits.Panels.Share,
            Sections = _splits.Sections.Share,
            Stack = _splits.Stack.Share
        };
        _savePaneLayout = true;
    }
}
