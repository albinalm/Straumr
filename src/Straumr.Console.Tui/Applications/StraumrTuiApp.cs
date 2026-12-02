using Straumr.Console.Tui.Screens.Components.Shared;
using Straumr.Console.Tui.Screens.Components.Workspace;
using Straumr.Core.Configuration;
using Straumr.Core.Models;
using Straumr.Core.Services.Interfaces;
using Tomlyn;
using XenoAtom.Terminal;
using XenoAtom.Terminal.UI;
using XenoAtom.Terminal.UI.Commands;
using XenoAtom.Terminal.UI.Controls;
using XenoAtom.Terminal.UI.Geometry;
using XenoAtom.Terminal.UI.Input;
using XenoAtom.Terminal.UI.Styling;
using HintBar = Straumr.Console.Tui.Screens.Components.Shared.HintBar;

namespace Straumr.Console.Tui.Applications;

public sealed class StraumrTuiApp
{
    private const string OpenPromptCommandId = "Straumr.OpenCommandPrompt";
    private const string PreviousPaneCommandId = "Straumr.PreviousPane";
    private const string NextPaneCommandId = "Straumr.NextPane";
    private const string SwitchWorkspaceCommandId = "Straumr.SwitchWorkspace";

    private static readonly TimeSpan MessageLifetime = TimeSpan.FromSeconds(5);

    private static readonly (TuiScreen Screen, string Name, string Alias, string Plural)[] Navigations =
    [
        (TuiScreen.Requests, "request", "rq", "requests"),
        (TuiScreen.Workspaces, "workspace", "ws", "workspaces"),
        (TuiScreen.Auths, "auth", "au", "auths"),
        (TuiScreen.Variables, "variable", "vr", "variables"),
        (TuiScreen.Secrets, "secret", "sc", "secrets")
    ];
    private readonly State<string?> _activeWorkspaceName = new(null);
    private readonly TuiCommandSetModel _commands = new();

    private readonly State<TuiScreen> _currentScreen;
    private readonly ExternalEditorService _editor;

    private readonly CancellationTokenSource _interruptSource = new();
    private readonly State<TuiCommandResultModel> _message = new(TuiCommandResultModel.None);
    private readonly CommandPrompt _prompt;
    private readonly QuickStartService _quickStart;
    private readonly QuickStartView? _quickStartView;
    private readonly Stack<(TuiScreen Screen, Visual? FocusTarget)> _returnScreens = new();
    private readonly Dictionary<TuiScreen, ITuiScreen> _screens;

    private readonly IStraumrSettingsService _settingsService;
    private readonly IStraumrStateService _stateService;
    private readonly IStraumrWorkspaceService _workspaceService;
    private readonly Queue<string> _submitted = new();
    private readonly ThemeSelectionService _themeSelection;
    private TerminalApp? _app;
    private bool _focusAfterNavigation;
    private Visual? _navigationFocus;
    private Visual? _focusOnAttach;
    private bool _initialized;
    private DateTimeOffset _messageExpiry;
    private TuiCommandResultModel? _pendingAnnouncement;
    private TuiExternalActionModel? _pendingExternalAction;
    private TuiPendingNavigationModel? _pendingNavigation;
    private bool _resetRequested;
    private bool _switchRequested;
    private ITuiScreen _screen;
    private bool _transientOpened;
    private bool _workspaceContextLoaded;

    public StraumrTuiApp(
        WorkspaceScreen workspaceScreen,
        RequestScreen requestScreen,
        AuthScreen authScreen,
        VariableScreen variableScreen,
        SecretScreen secretScreen,
        IStraumrStateService stateService,
        IStraumrSettingsService settingsService,
        IStraumrWorkspaceService workspaceService,
        ThemeSelectionService themeSelection,
        ExternalEditorService editor,
        QuickStartService quickStart)
    {
        _quickStart = quickStart;
        _settingsService = settingsService;
        _stateService = stateService;
        _workspaceService = workspaceService;
        _themeSelection = themeSelection;
        _editor = editor;
        _screens = new ITuiScreen[] { workspaceScreen, requestScreen, authScreen, variableScreen, secretScreen }
            .ToDictionary(screen => screen.Kind);
        TuiScreen initialScreen = stateService.State.CurrentWorkspace is null
            ? TuiScreen.Workspaces
            : TuiScreen.Requests;
        _currentScreen = new State<TuiScreen>(initialScreen);
        _screen = _screens[initialScreen];
        foreach (ITuiScreen screen in _screens.Values)
        {
            screen.NotificationRequested += Notify;
            screen.ExternalActionRequested += RequestExternalAction;
            screen.TransientScreenOpened += () => _transientOpened = true;
            screen.TransientScreenClosed += ReturnFromTransientScreen;
            SetOnShow(screen, ReferenceEquals(screen, _screen));
        }
        requestScreen.ReferenceRequested += reference =>
            _pendingNavigation = new TuiPendingNavigationModel(reference.IsSecret ? TuiScreen.Secrets : TuiScreen.Variables,
                string.Empty, false, TuiScreen.Requests)
            {
                Reference = reference,
                FocusTarget = requestScreen.ReferenceFocusTarget
            };
        requestScreen.LogEntryRequested += (screen, id) =>
            _pendingNavigation = new TuiPendingNavigationModel(screen, $"select {id}", false, null) { FocusScreen = true };
        SetCommands();

        _prompt = new CommandPrompt(_commands.Complete, _submitted.Enqueue);

        Visual footer = StraumrFooterHelpers.Create(
            () => _activeWorkspaceName.Value,
            () => _message.Value.Message,
            () => _message.Value.IsError ? StraumrStyleService.RedText : StraumrStyleService.MutedText,
            _prompt.Root,
            () => _prompt.IsOpen,
            BuildScreenMenu);

        Grid shell = new Grid()
            .Columns(new ColumnDefinition { Width = GridLength.Star() })
            .Rows(
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Star() },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto })
            .Cell(StraumrHeaderHelpers.Create(_currentScreen, _activeWorkspaceName, BuildScreenMenu), 0, 0)
            .Cell(StraumrSurfaceHelpers.HeaderDivider(), 1, 0)
            .Cell(new ZStack(_screens.Values.Select(screen => screen.Root).ToArray())
                .HorizontalAlignment(Align.Stretch)
                .VerticalAlignment(Align.Stretch), 2, 0)
            .Cell(StraumrSurfaceHelpers.FooterDivider(), 3, 0)
            .Cell(footer, 4, 0)
            .HorizontalAlignment(Align.Stretch)
            .VerticalAlignment(Align.Stretch);
        shell.BlockFieldTraversal();
        AddPaneCommands(shell);

        Group window = new Group()
            .Padding(new Thickness(0))
            .Content(shell)
            .HorizontalAlignment(Align.Stretch)
            .VerticalAlignment(Align.Stretch);
        window.SetStyle(StraumrStyleService.WindowGroup);

        Root = new WindowLayer(window);
        if (quickStart.Active)
        {
            foreach (ITuiScreen screen in _screens.Values)
            {
                SetOnShow(screen, false);
            }

            _quickStartView = new QuickStartView(quickStart, themeSelection);
            Root = new WindowLayer(_quickStartView.Root);
        }
    }

    public Visual Root { get; }

    public bool ExitRequested { get; private set; }

    public bool HasPendingExternalAction => _pendingExternalAction is not null;

    public bool RestartRequested { get; private set; }

    public TuiScreen CurrentScreen => _currentScreen.Value;

    public TuiCommandResultModel Message => _message.Value;

    private bool IsTyping => _app?.Root.IsTyping() == true && !_prompt.Root.Owns();

    private bool IsModalOpen
    {
        get
        {
            for (Visual? visual = _app?.FocusedElement; visual is not null; visual = visual.Parent)
            {
                if (visual is IModalVisual { IsModal: true } && !ReferenceEquals(visual, _prompt.Root))
                {
                    return true;
                }
            }

            return false;
        }
    }

    public void Announce(TuiCommandResultModel message)
    {
        if (message.Message is not null)
        {
            _pendingAnnouncement = message;
        }
    }

    public void ResumeOn(TuiScreen screen, TuiCommandResultModel message)
    {
        if (screen != _screen.Kind)
        {
            _pendingNavigation = new TuiPendingNavigationModel(screen, string.Empty, false, null);
        }

        _pendingAnnouncement = message.Message is null ? null : message;
    }

    public async Task UpdateAsync(TerminalApp app, CancellationToken cancellationToken)
    {
        AttachTo(app);

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken, _interruptSource.Token);
        CancellationToken token = linked.Token;

        if (_quickStartView is not null)
        {
            await _quickStartView.UpdateAsync(token);
            if (!_quickStart.Active)
            {
                _currentScreen.Value = TuiScreen.Requests;
                RestartRequested = true;
            }
            else if (_quickStartView.PreviewChanged)
            {
                RestartRequested = true;
            }

            return;
        }

        if (!_initialized)
        {
            _initialized = true;
            _focusAfterNavigation = true;
            await _screen.LoadAsync(token);
            AnnouncePending();
            await SetActiveWorkspaceAsync(_screen.ActiveWorkspaceName, token);
            return;
        }

        if (HasPendingExternalAction)
        {
            return;
        }

        _prompt.CloseIfFocusLost();
        ExpireMessage();
        await RunSubmittedCommandsAsync(token);
        if (ExitRequested || RestartRequested)
        {
            return;
        }

        if (_switchRequested)
        {
            _switchRequested = false;
            await OpenWorkspaceSwitchAsync(token);
        }

        if (_resetRequested)
        {
            _resetRequested = false;
            Notify(await ResetSettingsAsync(token));
            if (RestartRequested)
            {
                return;
            }
        }

        await NavigatePendingAsync(token);
        AnnouncePending();
        await _screen.UpdateAsync(token);
        await SetActiveWorkspaceAsync(_screen.ActiveWorkspaceName, token);
        if (_focusAfterNavigation && !IsModalOpen && !IsModalShown(app) && _screen.FocusTarget.App == app)
        {
            _focusAfterNavigation = false;
            app.Focus(_navigationFocus ?? _screen.FocusTarget);
            _navigationFocus = null;
        }

        RestoreStrayFocus(app);
    }

    private static void SetOnShow(ITuiScreen screen, bool onShow)
    {
        screen.Root.IsVisible = onShow;
        screen.FocusTarget.AutoFocus = onShow;
    }

    private void RestoreStrayFocus(TerminalApp app)
    {
        if (_prompt.IsOpen || IsModalOpen || _screen.FocusTarget.App != app)
        {
            return;
        }

        for (Visual? node = app.FocusedElement; node is not null; node = node.Parent)
        {
            if (ReferenceEquals(node, _screen.Root))
            {
                return;
            }
        }

        if (!IsModalShown(app))
        {
            app.Focus(_screen.FocusTarget);
        }
    }

    private async Task NavigatePendingAsync(CancellationToken cancellationToken)
    {
        if (_pendingNavigation is not { } pending)
        {
            return;
        }

        _pendingNavigation = null;

        if (pending.RunInPlace)
        {
            ITuiScreen target = _screens[pending.Screen];
            await target.LoadAsync(cancellationToken);
            TuiCommandResultModel result = await CreateScreenCommandSet(target)
                .ExecuteAsync(pending.Command, cancellationToken);
            if (!result.IsError)
            {
                await _screen.LoadAsync(cancellationToken);
            }

            Notify(result);
            return;
        }

        if (_screen.Kind != pending.Screen)
        {
            SetOnShow(_screen, false);
            _screen = _screens[pending.Screen];
            SetOnShow(_screen, true);
            _currentScreen.Value = pending.Screen;
            _message.Value = TuiCommandResultModel.None;
            SetCommands();
            await _screen.LoadAsync(cancellationToken);
            _focusAfterNavigation = true;
        }

        if (pending.Reference is null)
        {
            _navigationFocus = pending.FocusTarget;
        }

        if (pending.FocusScreen)
        {
            _focusAfterNavigation = true;
        }

        if (pending.Command.Length == 0 && pending.Reference is null)
        {
            return;
        }

        _transientOpened = false;
        TuiCommandResultModel dispatched = pending.Reference is { } reference
            ? _screen switch
            {
                SecretScreen secrets => secrets.OpenReference(reference.Name),
                VariableScreen variables => variables.OpenReference(reference.Name),
                _ => TuiCommandResultModel.Failed("cannot open this reference")
            }
            : await CreateScreenCommandSet(_screen).ExecuteAsync(pending.Command, cancellationToken);
        if (_transientOpened && pending.ReturnScreen is { } returnScreen)
        {
            _returnScreens.Push((returnScreen, pending.Reference is null ? null : pending.FocusTarget));
        }
        else if (dispatched.IsError && pending.Reference is not null && pending.ReturnScreen is { } source)
        {
            _pendingNavigation = new TuiPendingNavigationModel(source, string.Empty, false, null) { FocusTarget = pending.FocusTarget };
            _pendingAnnouncement = dispatched;
        }
        Notify(dispatched);
    }

    private void SetCommands()
    {
        _commands.Clear();
        _commands.Add(new TuiCommandModel("quit", QuitAsync) { Aliases = ["q", "exit"] });
        foreach ((TuiScreen screen, string name, string alias, string plural) in Navigations)
        {
            _commands.Add(NavigationCommand(screen, name, alias, plural));
        }

        _commands.Add(new TuiCommandModel("settings", (argument, _) => OpenSettings(argument))
        {
            Aliases = ["set"],
            AllowPrefixMatch = false
        });
        _commands.Add(new TuiCommandModel("reset", (argument, _) => ConfirmReset(argument))
        {
            AllowPrefixMatch = false
        });
        _commands.Add(new TuiCommandModel("theme", ThemeAsync)
        {
            AllowPrefixMatch = false,
            CompleteArgument = CompleteTheme
        });
        _commands.Add(new TuiCommandModel("layout", LayoutAsync)
        {
            AllowPrefixMatch = false,
            CompleteArgument = (argument, caret) => TuiCommandSetModel.Match(["v1", "v2"], argument[..Math.Clamp(caret, 0, argument.Length)], 0)
        });
        _commands.Add(new TuiCommandModel("animations", AnimationsAsync)
        {
            AllowPrefixMatch = false,
            CompleteArgument = (argument, caret) => TuiCommandSetModel.Match(["on", "off"], argument[..Math.Clamp(caret, 0, argument.Length)], 0)
        });
        _commands.Add(new TuiCommandModel("quickstart", (argument, token) => argument.Length > 0
                ? Task.FromResult(TuiCommandResultModel.Failed("usage: quickstart"))
                : BeginQuickStartAsync(token))
            { AllowPrefixMatch = false });
        foreach (TuiCommandModel command in _screen.PromptCommands)
        {
            _commands.Add(command);
        }
    }

    private Task<TuiCommandResultModel> OpenSettings(string argument)
    {
        if (argument.Length > 0)
        {
            return Task.FromResult(TuiCommandResultModel.Failed("usage: settings"));
        }

        if (!_editor.IsConfigured)
        {
            return Task.FromResult(TuiCommandResultModel.Failed("settings: no default editor is configured"));
        }

        RequestExternalAction(new TuiExternalActionModel(EditSettingsAsync, _screen.FocusTarget));
        return Task.FromResult(TuiCommandResultModel.None);
    }

    private Task<TuiCommandResultModel> ConfirmReset(string argument)
    {
        if (argument.Length > 0)
        {
            return Task.FromResult(TuiCommandResultModel.Failed("usage: reset"));
        }

        new ConfirmDialog("Reset settings", "Recreate settings.toml with factory defaults?",
            "Theme, keybindings, paths, and response preferences will reset. Workspaces and secrets remain. Quick start will open again.",
            "Reset", true, () => _resetRequested = true).Show();
        return Task.FromResult(TuiCommandResultModel.None);
    }

    private async Task<TuiCommandResultModel> ResetSettingsAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _settingsService.ResetAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return TuiCommandResultModel.Failed($"settings reset failed: {FirstLine(exception.Message)}");
        }

        _themeSelection.Apply();
        TuiCommandResultModel result = await BeginQuickStartAsync(cancellationToken);
        RestartRequested = true;
        return result.IsError ? result : TuiCommandResultModel.Ok("settings reset to defaults");
    }

    private async Task<TuiCommandResultModel> EditSettingsAsync(CancellationToken cancellationToken)
    {
        try
        {
            string path = await _settingsService.EnsureFileAsync(cancellationToken);
            await _editor.EditFileAsync(path, cancellationToken);
        }
        catch (ExternalEditorException exception)
        {
            return TuiCommandResultModel.Failed($"settings: {exception.Message}");
        }

        int previousKeybindVersion = StraumrKeybinds.Version;
        await _settingsService.LoadAsync(cancellationToken);
        bool themeChanged = _themeSelection.Apply();
        RestartRequested = themeChanged || previousKeybindVersion != StraumrKeybinds.Version;

        if (!_settingsService.Settings.QuickStartCompleted)
        {
            return await BeginQuickStartAsync(cancellationToken);
        }

        if (_themeSelection.Message is { } problem)
        {
            return TuiCommandResultModel.Failed(problem);
        }

        return themeChanged
            ? TuiCommandResultModel.Ok($"theme {StraumrStyleService.ThemeName}")
            : TuiCommandResultModel.None;
    }

    private async Task<TuiCommandResultModel> BeginQuickStartAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _quickStart.BeginAsync(cancellationToken);
        }
        catch (Exception exception) when (RequestScreen.IsRecoverable(exception))
        {
            return TuiCommandResultModel.Failed($"quick start could not load: {FirstLine(exception.Message)}");
        }

        RestartRequested = true;
        return TuiCommandResultModel.None;
    }

    private async Task<TuiCommandResultModel> ThemeAsync(string argument, CancellationToken cancellationToken)
    {
        string text = argument.Trim();
        if (text.Length == 0)
        {
            return TuiCommandResultModel.Ok($"theme {StraumrStyleService.ThemeName}");
        }

        string[] parts = text.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        if (parts is ["export", ..])
        {
            return Export(parts.Length > 1 ? parts[1] : null);
        }

        if (!TuiCommandArgumentHelpers.TryParseSingle(text, out string reference, out string? problem))
        {
            return TuiCommandResultModel.Failed($"theme: {problem}");
        }

        if (!StraumrThemeService.TryResolve(reference, _settingsService.SettingsDirectory, out _, out string? error))
        {
            return TuiCommandResultModel.Failed(error!);
        }

        int previousKeybindVersion = StraumrKeybinds.Version;
        try
        {
            await _settingsService.SetThemeAsync(reference, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or TomlException)
        {
            return TuiCommandResultModel.Failed($"theme not saved: {FirstLine(exception.Message)}");
        }

        bool themeChanged = _themeSelection.Apply();
        if (!themeChanged && previousKeybindVersion == StraumrKeybinds.Version)
        {
            return TuiCommandResultModel.Ok($"theme {StraumrStyleService.ThemeName}");
        }

        RestartRequested = true;
        return _themeSelection.Message is { } notice
            ? TuiCommandResultModel.Failed(notice)
            : TuiCommandResultModel.Ok($"theme {StraumrStyleService.ThemeName}");
    }

    private async Task<TuiCommandResultModel> LayoutAsync(string argument, CancellationToken cancellationToken)
    {
        string text = argument.Trim();
        string current = StraumrStyleService.IsModern ? "v2" : "v1";
        if (text.Length == 0)
        {
            return TuiCommandResultModel.Ok($"layout {current}");
        }

        if (!StraumrThemeService.TryParseLayout(text, out StraumrLayoutKind layout))
        {
            return TuiCommandResultModel.Failed("usage: layout v1|v2");
        }

        string chosen = layout == StraumrLayoutKind.V2 ? "v2" : "v1";
        return await SaveInterfaceAsync(token => _settingsService.SetLayoutAsync(chosen, token), $"layout {chosen}", cancellationToken);
    }

    private async Task<TuiCommandResultModel> AnimationsAsync(string argument, CancellationToken cancellationToken)
    {
        string text = argument.Trim().ToLowerInvariant();
        if (text.Length == 0)
        {
            return TuiCommandResultModel.Ok($"animations {(StraumrStyleService.Motion.Any ? "on" : "off")}");
        }

        bool? enabled = text switch
        {
            "on" or "true" or "yes" => true,
            "off" or "false" or "no" => false,
            _ => null
        };
        if (enabled is not { } value)
        {
            return TuiCommandResultModel.Failed("usage: animations on|off");
        }

        return await SaveInterfaceAsync(token => _settingsService.SetAnimationsAsync(value, token),
            $"animations {(value ? "on" : "off")}", cancellationToken);
    }

    private async Task<TuiCommandResultModel> SaveInterfaceAsync(
        Func<CancellationToken, Task> save, string done, CancellationToken cancellationToken)
    {
        try
        {
            await save(cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or TomlException)
        {
            return TuiCommandResultModel.Failed($"not saved: {FirstLine(exception.Message)}");
        }

        if (_themeSelection.Apply())
        {
            RestartRequested = true;
        }

        return _themeSelection.Message is { } notice ? TuiCommandResultModel.Failed(notice) : TuiCommandResultModel.Ok(done);
    }

    private TuiCommandResultModel Export(string? name)
    {
        string source = StraumrThemeService.BuiltInSource(BuiltInThemeHelpers.StraumrName)!;
        string file = string.IsNullOrWhiteSpace(name) ? "my-theme" : name.Trim();
        if (file.EndsWith(".toml", StringComparison.OrdinalIgnoreCase))
        {
            file = file[..^5];
        }

        string target = Path.Combine(_settingsService.SettingsDirectory, "themes", $"{file.ToLowerInvariant()}.toml");

        try
        {
            if (File.Exists(target))
            {
                return TuiCommandResultModel.Failed(
                    $"{PathFormatting.Display(target)} already exists; :theme export <name> writes another");
            }

            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllText(target, source);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return TuiCommandResultModel.Failed($"export failed: {exception.Message}");
        }

        return TuiCommandResultModel.Ok($"wrote {PathFormatting.Display(target)}");
    }

    private static string FirstLine(string message)
    {
        int end = message.IndexOfAny(['\r', '\n']);
        return end < 0 ? message : message[..end];
    }

    private TuiCommandCompletionModel CompleteTheme(string argument, int caret)
    {
        string text = argument[..Math.Clamp(caret, 0, argument.Length)];
        return text.StartsWith("export ", StringComparison.Ordinal)
            ? TuiCommandCompletionModel.None
            : TuiCommandSetModel.Match([.. StraumrThemeService.BuiltInNames, .. Installed(), "export"], text, 0);
    }

    private IEnumerable<string> Installed() => StraumrThemeService
        .Installed(_settingsService.SettingsDirectory)
        .Select(theme => theme.Name)
        .Where(name => !StraumrThemeService.BuiltInNames.Contains(name, StringComparer.OrdinalIgnoreCase));

    private IEnumerable<MenuItem> BuildScreenMenu() =>
        Navigations
            .OrderBy(navigation => navigation.Screen)
            .Select(navigation => new MenuItem(
                    new TextBlock(navigation.Screen.ToString().ToLowerInvariant())
                        .Style(StraumrStyleService.MenuText(StraumrStyleService.BrightText)))
                .Icon(new TextBlock(navigation.Screen == _currentScreen.Value ? "●" : " ")
                    .Style(StraumrStyleService.MenuText(StraumrStyleService.AccentText)))
                .Shortcut(new TextBlock($":{navigation.Alias}").Style(StraumrStyleService.MenuText(StraumrStyleService.MutedText)))
                .Action(() => _ = QueueNavigation(navigation.Screen, string.Empty)))
            .Append(new MenuItem(new TextBlock("settings").Style(StraumrStyleService.MenuText(StraumrStyleService.BrightText)))
                .Icon(new TextBlock(" ").Style(StraumrStyleService.MenuText(StraumrStyleService.MutedText)))
                .Shortcut(new TextBlock(":settings").Style(StraumrStyleService.MenuText(StraumrStyleService.MutedText)))
                .Action(() => _submitted.Enqueue("settings")));

    private TuiCommandModel NavigationCommand(TuiScreen screen, string name, string shortAlias, string plural) =>
        new(name, (argument, _) => QueueNavigation(screen, argument))
        {
            Aliases = [shortAlias, plural],
            AllowPrefixMatch = false,
            CompleteArgument = (argument, caret) => CreateScreenCommandSet(_screens[screen]).Complete(argument, caret)
        };

    private Task<TuiCommandResultModel> QueueNavigation(TuiScreen screen, string command)
    {
        bool fromElsewhere = _screen.Kind != screen;
        TuiCommandModel? destinationCommand = CreateScreenCommandSet(_screens[screen]).ResolveCommand(command);
        bool runInPlace = fromElsewhere && destinationCommand is { RunsInPlaceFromOtherScreens: true };
        _pendingNavigation = new TuiPendingNavigationModel(screen, command, runInPlace,
            fromElsewhere ? _screen.Kind : null);
        return Task.FromResult(TuiCommandResultModel.None);
    }

    private void ReturnFromTransientScreen()
    {
        if (_returnScreens.TryPop(out (TuiScreen Screen, Visual? FocusTarget) destination))
        {
            _pendingNavigation = new TuiPendingNavigationModel(destination.Screen, string.Empty, false, null) { FocusTarget = destination.FocusTarget };
        }
    }

    private static TuiCommandSetModel CreateScreenCommandSet(ITuiScreen screen)
    {
        var commands = new TuiCommandSetModel();
        foreach (TuiCommandModel command in screen.PromptCommands)
        {
            commands.Add(command);
        }

        return commands;
    }

    private async Task SetActiveWorkspaceAsync(string? name, CancellationToken cancellationToken)
    {
        if (_workspaceContextLoaded && _activeWorkspaceName.Value == name)
        {
            return;
        }

        _workspaceContextLoaded = true;
        _activeWorkspaceName.Value = name;

        foreach (ITuiScreen screen in _screens.Values.Where(screen => !ReferenceEquals(screen, _screen)))
        {
            await screen.LoadAsync(cancellationToken);
        }
    }

    public void RequestExit() => ExitRequested = true;

    private Command BuildInterruptCommand() =>
        new()
        {
            Id = "Straumr.Interrupt",
            LabelMarkup = "Cancel",
            Gesture = TuiKeybindHelpers.Get("Straumr.Interrupt"),
            Importance = CommandImportance.Secondary,
            Presentation = CommandPresentation.None,
            Execute = _ => RequestInterrupt()
        };

    private void RequestInterrupt()
    {
        _interruptSource.Cancel();
        RequestExit();
    }

    public async Task RunPendingExternalActionAsync(CancellationToken cancellationToken)
    {
        TuiExternalActionModel? action = _pendingExternalAction;
        _pendingExternalAction = null;
        if (action is null)
        {
            return;
        }

        Notify(await action.ExecuteAsync(cancellationToken));
        _focusOnAttach = action.FocusTarget;
    }

    private void AttachTo(TerminalApp app)
    {
        if (ReferenceEquals(_app, app))
        {
            return;
        }

        _app = app;
        TuiWindowHelpers.AttachTo(app);

        app.Root.SetStyle(Theme.Key, StraumrStyleService.FrameworkTheme);
        app.Root.SetStyle(SpinnerStyle.Key, StraumrStyleService.LoadingSpinner);

        app.RemoveGlobalCommand(TerminalApp.DefaultQuitCommandId);
        foreach (Command command in BuildOpenPromptCommands())
        {
            app.AddGlobalCommand(command);
        }

        app.AddGlobalCommand(BuildInterruptCommand());
        app.AddGlobalCommand(BuildSurfaceCommand(KeysPopup.CommandId, "Keys", () => ShowKeys(app)));
        app.AddGlobalCommand(BuildSurfaceCommand($"{KeysPopup.CommandId}.Shifted", "Keys", () => ShowKeys(app), true));
        app.AddGlobalCommand(BuildSurfaceCommand(FinderDialog.CommandId, "Find", ShowFinder));
        app.AddGlobalCommand(BuildSurfaceCommand(SwitchWorkspaceCommandId, "Workspace", () => _switchRequested = true));
        app.AddGlobalCommand(new Command
        {
            Id = HintBar.MoreCommandId,
            LabelMarkup = "More keys",
            Gesture = TuiKeybindHelpers.Get(HintBar.MoreCommandId),
            Importance = CommandImportance.Secondary,
            Presentation = CommandPresentation.None,
            CanExecute = _ => StraumrStyleService.IsModern && !_prompt.IsOpen && !IsTyping,
            IsVisible = _ => StraumrStyleService.IsModern && !IsTyping,
            ConsumesGestureWhenUnavailable = false,
            Execute = _ => HintBar.ToggleExpanded()
        });

        if (_focusOnAttach is not { } focusTarget)
        {
            return;
        }

        _focusOnAttach = null;
        app.Focus(focusTarget);
    }

    private void AddPaneCommands(Visual shell)
    {
        foreach ((string id, string label, int step) in ((string, string, int)[])
                 [(NextPaneCommandId, "Next pane", 1), (PreviousPaneCommandId, "Previous pane", -1)])
        {
            foreach (string commandId in (string[])[id, id + "Alternate"])
            {
                shell.AddCommand(new Command
                {
                    Id = commandId,
                    LabelMarkup = label,
                    Gesture = TuiKeybindHelpers.Get(commandId),
                    Importance = CommandImportance.Secondary,
                    Presentation = commandId == id ? CommandPresentation.CommandBar : TuiKeybindHelpers.SecondaryPresentation(id),
                    CanExecute = _ => !shell.IsTyping(),
                    IsVisible = _ => !shell.IsTyping(),
                    ConsumesGestureWhenUnavailable = false,
                    Execute = _ => _app?.FocusPane(_screen.Root, step)
                });
            }
        }
    }

    private void RequestExternalAction(TuiExternalActionModel action)
    {
        _pendingExternalAction ??= action;
    }

    private IEnumerable<Command> BuildOpenPromptCommands()
    {
        yield return BuildOpenPromptCommand(
            OpenPromptCommandId,
            CommandPresentation.CommandBar);
        yield return BuildOpenPromptCommand(
            $"{OpenPromptCommandId}.Shifted",
            CommandPresentation.None);
    }

    private Command BuildOpenPromptCommand(
        string id,
        CommandPresentation presentation) =>
        new()
        {
            Id = id,
            LabelMarkup = "Command",
            Gesture = TuiKeybindHelpers.Get(id),
            Importance = CommandImportance.Secondary,
            Presentation = presentation,
            CanExecute = _ => !_quickStart.Active && !_prompt.IsOpen && !IsModalOpen && !IsTyping,
            IsVisible = _ => !_quickStart.Active && !IsModalOpen && !IsTyping,
            ConsumesGestureWhenUnavailable = false,
            Execute = _ => OpenPrompt()
        };

    private Command BuildSurfaceCommand(string id, string label, Action execute, bool shifted = false) =>
        new()
        {
            Id = id,
            LabelMarkup = label,
            Gesture = TuiKeybindHelpers.Get(id),
            Importance = CommandImportance.Secondary,
            Presentation = StraumrStyleService.IsModern && !shifted ? CommandPresentation.CommandBar : CommandPresentation.None,
            CanExecute = _ => !_quickStart.Active && !_prompt.IsOpen && !IsModalOpen && !IsTyping,
            IsVisible = _ => !_quickStart.Active && !IsModalOpen && !IsTyping,
            ConsumesGestureWhenUnavailable = false,
            Execute = _ => execute()
        };

    private void ShowKeys(TerminalApp app)
    {
        if (app.FocusedElement is { } focus)
        {
            KeysPopup.Create(app, focus).Show();
        }
    }

    private void ShowFinder() =>
        FinderDialog.Create(_screens.Values.SelectMany(screen => screen.FinderItems()).ToList(),
            item => _pendingNavigation = new TuiPendingNavigationModel(item.Screen, $"select {item.Id}", false, null)
            {
                FocusScreen = true
            }).Show();

    private async Task OpenWorkspaceSwitchAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<StraumrWorkspace> workspaces;
        try
        {
            workspaces = await _workspaceService.ListAsync(cancellationToken);
        }
        catch (Exception exception) when (RequestScreen.IsRecoverable(exception))
        {
            Notify(TuiCommandResultModel.Failed($"workspaces could not load: {FirstLine(exception.Message)}"));
            return;
        }

        if (workspaces.Count == 0)
        {
            Notify(TuiCommandResultModel.Failed("Create a workspace first."));
            return;
        }

        WorkspacePickerDialog.Use(workspaces.OrderBy(workspace => workspace.Name, StringComparer.OrdinalIgnoreCase).ToList(),
            _stateService.State.CurrentWorkspace?.Id,
            workspace => _ = QueueNavigation(TuiScreen.Workspaces, $"use {workspace.Id}")).Show();
    }

    private bool IsModalShown(TerminalApp app) =>
        app.Root.EnumerateVisualsDepthFirst().Any(visual =>
            visual is IModalVisual { IsModal: true } && !ReferenceEquals(visual, _prompt.Root));

    private void OpenPrompt()
    {
        _message.Value = TuiCommandResultModel.None;
        _prompt.Open();
    }

    private async Task RunSubmittedCommandsAsync(CancellationToken cancellationToken)
    {
        while (_submitted.Count > 0)
        {
            Notify(await _commands.ExecuteAsync(_submitted.Dequeue(), cancellationToken));
        }
    }

    private void AnnouncePending()
    {
        if (_pendingNavigation is not null || _pendingAnnouncement is not { } announcement)
        {
            return;
        }

        _pendingAnnouncement = null;
        Notify(announcement);
    }

    private void Notify(TuiCommandResultModel result)
    {
        _message.Value = result;
        if (result.Message is not null)
        {
            _messageExpiry = DateTimeOffset.UtcNow + MessageLifetime;
        }
    }

    private void ExpireMessage()
    {
        if (_message.Value.Message is not null && DateTimeOffset.UtcNow >= _messageExpiry)
        {
            _message.Value = TuiCommandResultModel.None;
        }
    }

    private Task<TuiCommandResultModel> QuitAsync(string argument, CancellationToken cancellationToken)
    {
        if (argument.Length > 0)
        {
            return Task.FromResult(TuiCommandResultModel.Failed("usage: quit"));
        }

        RequestExit();
        return Task.FromResult(TuiCommandResultModel.None);
    }
}
