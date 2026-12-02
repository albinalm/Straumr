using Straumr.Console.Tui.Screens.Components.Shared;
using XenoAtom.Terminal.UI;
using XenoAtom.Terminal.UI.Commands;
using XenoAtom.Terminal.UI.Controls;

namespace Straumr.Console.Tui.Screens.Components.Editor;

internal sealed class ResourceEditorView
{
    private static readonly TimeSpan NoticeLifetime = TimeSpan.FromSeconds(5);

    private static readonly TimeSpan SavedLifetime = TimeSpan.FromSeconds(1);
    private readonly Action _closed;

    private readonly Dialog _dialog;
    private readonly State<bool> _dirty;
    private readonly EditorForm[] _forms;

    private readonly State<string> _headerName;

    private readonly State<bool> _isNew;

    private readonly State<bool> _justSaved = new(false);
    private readonly Func<string> _name;
    private readonly State<string> _notice = new(string.Empty);
    private readonly State<bool> _noticeError = new(false);
    private readonly PagedPane _pages;
    private readonly Action _save;
    private readonly Func<string?>? _saveWarning;
    private readonly State<bool> _saving = new(false);

    private bool _closeAfterSave;
    private SavedFlashVisual? _flash;
    private bool _focused;
    private DateTimeOffset _noticeUntil;

    private Visual? _resumeFocus;
    private bool _suspended;

    public ResourceEditorView(
        Func<string> name,
        Func<string?> workspaceName,
        Visual summary,
        bool isNew,
        EditorForm[] pages,
        Action save,
        Action closed,
        Func<bool> hasChanges,
        string? sourceName = null,
        Visual? initialFocus = null,
        Func<string?>? saveWarning = null)
    {
        _forms = pages;
        _save = save;
        _saveWarning = saveWarning;
        _closed = closed;
        _resumeFocus = initialFocus;
        _name = name;
        _headerName = new State<string>(name());
        _isNew = new State<bool>(isNew);
        _dirty = new State<bool>(isNew);

        foreach (EditorForm form in _forms)
        {
            form.Changed += () =>
            {
                foreach (EditorForm page in _forms)
                {
                    page.Commit();
                }

                _dirty.Value = _isNew.Value || hasChanges();
            };
        }

        _pages = EditorChromeHelpers.Pages(
            _forms.Select(form => new PagedPanePageModel(form.Title, form.Root, () => form.FocusTarget)
            {
                Visible = () => form.Applies
            }).ToArray());

        Visual content = StraumrStyleService.IsModern
            ? EditorChromeHelpers.Modern(BuildPanel(summary, sourceName), BuildFooter(workspaceName))
            : EditorChromeHelpers.Classic(
                StraumrHeaderHelpers.Create(() => _headerName.Value, workspaceName),
                BuildBar(summary, sourceName),
                _pages.TabRule!,
                ResourceScreenLayoutHelpers.Pane(_pages.Root),
                BuildFooter(workspaceName));

        _dialog = StraumrDialogHelpers.CreateScreen(content);
        AddSaveCommands();
        _dialog.AddCommand(new Command
        {
            Id = "Editor.Close",
            LabelMarkup = "Back",
            Gesture = TuiKeybindHelpers.Get("Editor.Close"),
            Importance = CommandImportance.Primary,
            Presentation = CommandPresentation.CommandBar,
            CanExecute = _ => !_saving.Value,
            IsVisible = _ => !_saving.Value,
            ConsumesGestureWhenUnavailable = false,
            Execute = _ => Close()
        });
    }

    public void Show() => TuiWindowHelpers.Show(_dialog, FocusPage);

    public void Update()
    {
        Resume();
        _headerName.Value = _name();
        foreach (EditorForm form in _forms)
        {
            form.Sync();
        }

        _pages.Sync();
        FocusPage();
        if (_notice.Value.Length > 0 && DateTimeOffset.UtcNow >= _noticeUntil)
        {
            _notice.Value = string.Empty;
        }
    }

    public void Suspend()
    {
        if (_suspended)
        {
            return;
        }

        _suspended = true;
        _resumeFocus = _dialog.App?.FocusedElement;
        _dialog.Close();
    }

    public void Report(string message, bool error) => Notify(message, error);

    public void TrySave()
    {
        if (_saving.Value)
        {
            return;
        }

        foreach (EditorForm form in _forms)
        {
            form.Commit();
        }

        for (int index = 0; index < _forms.Length; index++)
        {
            if (_forms[index].Validate() is not { } problem)
            {
                continue;
            }

            _pages.Select(index);
            _forms[index].Validate();
            Notify(problem, true);
            _closeAfterSave = false;
            return;
        }

        _saving.Value = true;
        if (_saveWarning?.Invoke() is { } warning)
        {
            new ConfirmDialog(
                "URL warning",
                "Save this request anyway?",
                warning,
                "Save anyway",
                false,
                _save,
                cancel: () =>
                {
                    _saving.Value = false;
                    _closeAfterSave = false;
                }).Show();
            return;
        }
        _save();
    }

    public bool Saved()
    {
        _saving.Value = false;
        _dirty.Value = false;
        _isNew.Value = false;
        if (_closeAfterSave)
        {
            _closeAfterSave = false;
            CloseNow();
            return true;
        }

        _justSaved.Value = true;
        _flash?.Arm(SavedLifetime);
        return false;
    }

    public void Failed(string message)
    {
        _closeAfterSave = false;
        _saving.Value = false;
        Notify(message, true);
    }

    private void Close()
    {
        if (!_dirty.Value)
        {
            CloseNow();
            return;
        }

        new ConfirmDialog(
            "Unsaved changes",
            "Close without saving?",
            "Nothing typed here has been written yet. Discarding loses it.",
            "Discard",
            true,
            CloseNow,
            alternateLabel: "Save and close",
            alternate: SaveAndClose).Show();
    }

    private void SaveAndClose()
    {
        if (_saving.Value)
        {
            return;
        }

        _closeAfterSave = true;
        TrySave();
    }

    private void CloseNow()
    {
        _dialog.Close();
        _closed();
    }

    private void Resume()
    {
        if (!_suspended)
        {
            return;
        }

        _suspended = false;
        _focused = false;
        TuiWindowHelpers.Show(_dialog);
    }

    private void FocusPage()
    {
        if (_focused || _pages.FocusTarget.App is not { } app)
        {
            return;
        }

        _focused = true;
        Visual target = _resumeFocus ?? _pages.FocusTarget;
        _resumeFocus = null;
        app.Focus(target);
    }

    private void Notify(string message, bool error)
    {
        _notice.Value = message;
        _noticeError.Value = error;
        _noticeUntil = DateTimeOffset.UtcNow + NoticeLifetime;
    }

    private Visual BuildBar(Visual summary, string? sourceName)
    {
        _flash = new SavedFlashVisual(SaveStatus(), _justSaved);

        Visual right = sourceName is null
            ? _flash
            : new HStack(
                    new TextBlock("Source").Style(StraumrStyleService.MutedText),
                    new TextBlock(SecretFormatting.Display(sourceName)).Style(StraumrStyleService.PrimaryText),
                    _flash)
                .Spacing(2);

        return StraumrSurfaceHelpers.Inset(
            StraumrSurfaceHelpers.Bar(summary, right),
            ResourceScreenLayoutHelpers.PaneInset);
    }

    private PanelModel BuildPanel(Visual summary, string? sourceName)
    {
        _flash = new SavedFlashVisual(SaveStatus(), _justSaved);
        Visual head = sourceName is null
            ? summary
            : StraumrSurfaceHelpers.Bar(summary, new HStack(
                    new TextBlock("Source").Style(StraumrStyleService.MutedText),
                    new TextBlock(SecretFormatting.Display(sourceName)).Style(StraumrStyleService.PrimaryText))
                .Spacing(2));
        SavedFlashVisual flash = _flash;
        return new PanelModel(ModernPanelHelpers.Detail(() => head, _pages.Root),
            new HStack(new TextBlock(() => _headerName.Value).Style(StraumrStyleService.BrightText),
                    new TextBlock("─").Style(StraumrStyleService.MutedText),
                    _pages.TabStrip)
                .Spacing(1))
        {
            TopRightVisual = () => flash,
            FocusTarget = () => _pages.FocusTarget
        };
    }

    private Visual SaveStatus() =>
        new HStack(
                new TextBlock(() => _saving.Value ? "●" : _dirty.Value ? "●" : "○")
                    .Style(() => _saving.Value
                        ? StraumrStyleService.AccentText
                        : _dirty.Value
                            ? StraumrStyleService.AmberText
                            : _justSaved.Value
                                ? StraumrStyleService.GreenText
                                : StraumrStyleService.MutedText),
                new TextBlock(() => _saving.Value
                        ? "saving"
                        : _dirty.Value
                            ? _isNew.Value ? "not created yet" : "unsaved changes"
                            : "saved")
                    .Style(() => _saving.Value
                        ? StraumrStyleService.AccentText
                        : _justSaved.Value
                            ? StraumrStyleService.GreenText
                            : StraumrStyleService.MutedBrightText)
                    .Trimming(TextTrimming.EndEllipsis))
            .Spacing(1);

    private Visual BuildFooter(Func<string?> workspaceName) =>
        StraumrFooterHelpers.Create(
            () =>
            [
                (workspaceName() ?? "no workspace", workspaceName() is null ? StraumrStyleService.MutedText : StraumrStyleService.GreenText),
                (_headerName.Value, StraumrStyleService.BrightText)
            ],
            () => _notice.Value.Length == 0 ? null : _notice.Value,
            () => _noticeError.Value ? StraumrStyleService.RedText : StraumrStyleService.GreenText);

    private void AddSaveCommands()
    {
        _dialog.AddCommand(SaveCommand("Editor.Save", "Save", CommandPresentation.CommandBar, TrySave));
        _dialog.AddCommand(SaveCommand("Editor.Save.Letter", "Save", CommandPresentation.None, TrySave));
        _dialog.AddCommand(SaveCommand("Editor.SaveAndClose", "Save and close", CommandPresentation.CommandBar, SaveAndClose));
        _dialog.AddCommand(SaveCommand("Editor.SaveAndClose.Letter", "Save and close", CommandPresentation.None, SaveAndClose));
    }

    private Command SaveCommand(string id, string label, CommandPresentation presentation, Action execute) => new()
    {
        Id = id,
        LabelMarkup = label,
        Gesture = TuiKeybindHelpers.Get(id),
        Importance = CommandImportance.Primary,
        Presentation = presentation,
        CanExecute = _ => !_saving.Value,
        IsVisible = _ => !_saving.Value,
        ConsumesGestureWhenUnavailable = false,
        Execute = _ => execute()
    };
}
