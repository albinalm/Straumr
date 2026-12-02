using Straumr.Console.Tui.Screens.Components.Shared;
using Straumr.Core.Enums;
using Straumr.Core.Exceptions;
using Straumr.Core.Helpers;
using Straumr.Core.Models;
using XenoAtom.Terminal.UI;
using XenoAtom.Terminal.UI.Commands;
using XenoAtom.Terminal.UI.Controls;
using XenoAtom.Terminal.UI.Text;

namespace Straumr.Console.Tui.Screens.Components.Request;

internal sealed class ResponseBodyReader
{
    private const string HeaderPrefix = "header:";
    private const string RegexPrefix = "regex:";
    private const string TreeCommandId = "ResponseBody.Tree";
    private const string QueryCommandId = "ResponseBody.Query";

    private readonly Action<ResponseQueryModel> _capture;
    private readonly ResourceFilterInput _input;
    private readonly Func<int> _limit;
    private readonly Action<string, bool> _notify;
    private readonly Action? _open;
    private readonly State<bool> _oversized = new(false);
    private readonly State<bool> _querying = new(false);
    private readonly State<string?> _queryError = new(null);
    private readonly State<ResponseQueryModel?> _result = new(null);
    private readonly ScrollableContent _resultView;
    private readonly State<bool> _treeAvailable = new(false);
    private readonly State<bool> _treeMode = new(true);
    private readonly JsonTreeView _tree;
    private readonly TextBlock _status;
    private StraumrResponse? _response;
    private Visual? _text;

    public ResponseBodyReader(Action<string, bool> notify, Func<int> limit, Action? open, Action<ResponseQueryModel> capture, Func<bool> expandTree)
    {
        _notify = notify;
        _open = open;
        _limit = limit;
        _capture = capture;
        _tree = new JsonTreeView(notify, open, expandTree);
        _resultView = new ScrollableContent(new ComputedVisual(BuildResult), false);
        _input = new ResourceFilterInput(InputConfig)
        {
            PromptMarkup = "/",
            Placeholder = "users.0.email · header:Name · regex:pattern",
            LineMode = PromptEditorLineMode.SingleLine,
            EnableGhostCompletion = false,
            EnableWordHints = false,
            IsTabStop = false,
            HorizontalAlignment = Align.Stretch
        };
        _input.SetStyle(StraumrStyleService.CommandPrompt);
        _input.Highlighter = new Delegator<PromptEditorHighlighter>(Highlight);
        _input.TextChanged = Changed;
        _input.AcceptedRouted += (_, _) => Accept();
        _input.CanceledRouted += (_, _) => CloseQuery();
        _status = new TextBlock(StatusText)
            .Style(StraumrStyleService.MutedBrightText)
            .Trimming(TextTrimming.EndEllipsis);
    }

    public Visual Root { get; private set; } = null!;

    public Visual FocusTarget =>
        _result.Value is not null ? _resultView : TreeShown ? _tree.Root : _text ?? Root;

    private bool TreeShown => _treeMode.Value && _treeAvailable.Value;

    private static PromptEditorConfig InputConfig => PromptEditorConfig.Default with
    {
        AcceptCommand = PromptEditorConfig.Default.AcceptCommand with
        {
            LabelMarkup = "Capture",
            Gesture = TuiKeybindHelpers.Get("ResourceFilter.Accept")
        },
        CancelCommand = PromptEditorConfig.Default.CancelCommand with
        {
            LabelMarkup = "Close",
            Gesture = TuiKeybindHelpers.Get("ResourceFilter.Cancel")
        },
        InsertNewLineCommand = PromptEditorConfig.Default.InsertNewLineCommand with { Gesture = null },
        CompleteCommand = PromptEditorConfig.Default.CompleteCommand with { Gesture = null },
        HistoryPreviousCommand = PromptEditorConfig.Default.HistoryPreviousCommand with { Gesture = null },
        HistoryNextCommand = PromptEditorConfig.Default.HistoryNextCommand with { Gesture = null }
    };

    public Visual Attach(Visual text)
    {
        _text = text;
        Root = new Grid()
            .Columns(new ColumnDefinition { Width = GridLength.Star() })
            .Rows(
                new RowDefinition { Height = GridLength.Star() },
                new RowDefinition { Height = GridLength.Auto })
            .Cell(new ZStack(
                    _tree.Root.IsVisible(() => _result.Value is null && TreeShown),
                    text.IsVisible(() => _result.Value is null && !TreeShown),
                    _resultView.IsVisible(() => _result.Value is not null))
                .HorizontalAlignment(Align.Stretch)
                .VerticalAlignment(Align.Stretch), 0, 0)
            .Cell(_input.MaxHeight(() => _querying.Value ? int.MaxValue : 0), 1, 0)
            .HorizontalAlignment(Align.Stretch)
            .VerticalAlignment(Align.Stretch);
        Root.AddCommand(BuildCommand(TreeCommandId, "Tree / text", ToggleTree,
            () => !_querying.Value && (_treeAvailable.Value || _oversized.Value)));
        if (_open is { } open)
        {
            Root.AddCommand(BuildCommand("ResponseBody.Open", "Open in editor", open,
                () => !_querying.Value && !string.IsNullOrEmpty(_response?.Content)));
        }

        foreach (string id in (string[])[QueryCommandId, $"{QueryCommandId}.Shifted"])
        {
            Root.AddCommand(BuildCommand(id, "Query", OpenQuery, () => !_querying.Value && _response is not null,
                id == QueryCommandId ? CommandPresentation.CommandBar : CommandPresentation.None));
        }
        return Root;
    }

    public Visual? Status() =>
        _querying.Value || _oversized.Value || TreeShown && !string.IsNullOrEmpty(_tree.SelectedPath) ? _status : null;

    public void SetResponse(StraumrResponse? response)
    {
        if (response is not null && ReferenceEquals(response, _response))
        {
            return;
        }

        _response = response;
        CloseQuery();
        string? body = response?.Content;
        bool json = response is not null && !string.IsNullOrEmpty(body) &&
                    ContentFormatHelpers.Detect(HeaderFormatting.ContentType(response.ResponseHeaders), body) == ContentLanguage.Json;
        _oversized.Value = json && body!.Length > _limit();
        _treeAvailable.Value = json && !_oversized.Value && _tree.Load(body!);
        if (!_treeAvailable.Value)
        {
            _tree.Clear();
        }
    }

    private string StatusText()
    {
        if (_querying.Value)
        {
            return _result.Value is not null ? "query · 1 match"
                : Pending() ? "Enter runs the regex"
                : _queryError.Value is not null ? "query · no match" : "query";
        }

        return _oversized.Value ? "too large for the tree · text" : _tree.SelectedPath ?? string.Empty;
    }

    private bool Pending() => (_input.Text ?? string.Empty).StartsWith(RegexPrefix, StringComparison.OrdinalIgnoreCase);

    private Command BuildCommand(string id, string label, Action execute, Func<bool> available,
        CommandPresentation presentation = CommandPresentation.CommandBar) =>
        new()
        {
            Id = id,
            LabelMarkup = label,
            Gesture = TuiKeybindHelpers.Get(id),
            Importance = CommandImportance.Secondary,
            Presentation = presentation,
            CanExecute = _ => available() && !Root.IsTyping(),
            IsVisible = _ => available() && !Root.IsTyping(),
            ConsumesGestureWhenUnavailable = false,
            Execute = _ => TuiKeybindHelpers.Run(id, execute)
        };

    private void ToggleTree()
    {
        if (_oversized.Value)
        {
            _notify($"This body is over the {ContentFormatting.Size(_limit())} highlight limit, so it stays text.", true);
            return;
        }

        _treeMode.Value = !_treeMode.Value;
        FocusLater();
    }

    private void OpenQuery()
    {
        _querying.Value = true;
        _queryError.Value = null;
        _input.Text = _tree.SelectedPath ?? string.Empty;
        _input.PendingEcho = TuiKeybindHelpers.OpeningEcho;
        _input.CaretIndex = (_input.Text ?? string.Empty).Length;
        _input.Activate();
        Changed(_input.Text ?? string.Empty);
    }

    private void CloseQuery()
    {
        bool focused = _input.HasFocus;
        _querying.Value = false;
        _queryError.Value = null;
        _result.Value = null;
        _input.Deactivate();
        if (focused)
        {
            FocusLater();
        }
    }

    private void Changed(string text)
    {
        if (!_querying.Value)
        {
            return;
        }

        if (Pending())
        {
            _result.Value = null;
            _queryError.Value = null;
            return;
        }

        Evaluate(text);
    }

    private void Accept()
    {
        string text = _input.Text ?? string.Empty;
        if (Pending())
        {
            Evaluate(text);
        }

        if (_result.Value is { } result)
        {
            _capture(result);
        }
        else if (_queryError.Value is { } error)
        {
            _notify(error, true);
        }
    }

    private void Evaluate(string text)
    {
        if (_response is not { } response)
        {
            return;
        }

        (ExtractionSource source, string expression) = Parse(text);
        try
        {
            string value = ResponseValueExtractor.Extract(response.Content ?? string.Empty, response.ResponseHeaders, source,
                expression, false);
            _result.Value = new ResponseQueryModel(source, expression, value);
            _queryError.Value = null;
        }
        catch (StraumrException exception)
        {
            _result.Value = null;
            _queryError.Value = exception.Message;
        }
    }

    private static (ExtractionSource Source, string Expression) Parse(string text) =>
        text.StartsWith(HeaderPrefix, StringComparison.OrdinalIgnoreCase)
            ? (ExtractionSource.ResponseHeader, text[HeaderPrefix.Length..].Trim())
            : text.StartsWith(RegexPrefix, StringComparison.OrdinalIgnoreCase)
                ? (ExtractionSource.Regex, text[RegexPrefix.Length..])
                : (ExtractionSource.JsonPath, text.Trim());

    private Visual BuildResult()
    {
        if (_result.Value is not { } result)
        {
            return new VStack();
        }

        string value = ContentFormatHelpers.TryFormat(ContentLanguage.Json, result.Value, true, out string? formatted)
            ? formatted
            : result.Value;
        Func<string, StyledRun[]>? highlight = SyntaxHighlighting.For(ContentLanguage.Json);
        return new VStack(value.Replace("\r", string.Empty).Split('\n')
                .Select(line => (Visual)new Paragraph(line.Length == 0 ? " " : line)
                    .Runs(highlight is null ? [] : highlight(line))
                    .Trimming(TextTrimming.EndEllipsis)
                    .HorizontalAlignment(Align.Stretch))
                .ToArray())
            .HorizontalAlignment(Align.Stretch);
    }

    private void FocusLater()
    {
        if (Root.App is { } app)
        {
            app.Post(() => app.Focus(FocusTarget));
        }
    }

    private static void Highlight(in PromptEditorHighlightRequest request, List<StyledRun> runs) =>
        runs.Add(new StyledRun(0, request.Snapshot.Length, StraumrStyleService.CommandPromptText));
}
