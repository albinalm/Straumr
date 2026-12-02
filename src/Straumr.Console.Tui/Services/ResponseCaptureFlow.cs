using Straumr.Console.Tui.Screens.Components.Shared;
using Straumr.Core.Enums;
using Straumr.Core.Exceptions;
using Straumr.Core.Models;
using Straumr.Core.Services.Interfaces;

namespace Straumr.Console.Tui.Services;

internal sealed class ResponseCaptureFlow(
    IStraumrVariableService variables,
    IStraumrRequestService requests,
    Action<TuiCommandResultModel> notify)
{
    private const int PreviewLength = 60;
    private const string RegexName = "capture";

    private static readonly (bool EverySend, ResourceRowModel Row)[] Modes =
    [
        (false, new ResourceRowModel("Set once", "Write the value into a variable now")),
        (true, new ResourceRowModel("Capture on every send", "Update a variable each time this request is sent"))
    ];

    private Func<CancellationToken, Task<bool>>? _pending;

    public void Begin(StraumrWorkspaceEntry workspace, Guid requestId, ResponseQueryModel query) =>
        new PickerDialog<bool>(
            new PickerDialogModel("Capture to variable", $"{Describe(query)} = {Preview(query.Value)}", "filter", "Nothing matches.",
                "Choose"),
            filter => Modes.Where(mode => mode.Row.Name.Contains(filter.Trim(), StringComparison.OrdinalIgnoreCase)),
            everySend => _pending = token => ChooseVariableAsync(workspace, requestId, query, everySend, token)).Show();

    public async Task<bool> UpdateAsync(CancellationToken cancellationToken)
    {
        if (_pending is not { } operation)
        {
            return false;
        }

        _pending = null;
        try
        {
            return await operation(cancellationToken);
        }
        catch (Exception exception) when (exception is StraumrException or IOException or UnauthorizedAccessException)
        {
            notify(TuiCommandResultModel.Failed($"capture failed: {exception.Message}"));
            return false;
        }
    }

    private async Task<bool> ChooseVariableAsync(StraumrWorkspaceEntry workspace, Guid requestId, ResponseQueryModel query,
        bool everySend, CancellationToken cancellationToken)
    {
        IReadOnlyList<StraumrVariable> plain = (await variables.ListAsync(workspace, cancellationToken))
            .Where(variable => variable.Source is null)
            .OrderBy(variable => variable.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        new PickerDialog<StraumrVariable?>(
            new PickerDialogModel(everySend ? "Capture on every send" : "Set once", "Choose the variable that receives the value.",
                "filter variables", "No variables match this filter.", "Choose"),
            filter => Rows(plain, filter.Trim()),
            variable =>
            {
                if (variable is null)
                {
                    PromptForName(workspace, requestId, query, everySend);
                    return;
                }

                _pending = token => ApplyAsync(workspace, requestId, query, everySend, variable, token);
            }).Show();
        return false;
    }

    private static IEnumerable<(StraumrVariable? Item, ResourceRowModel Row)> Rows(IReadOnlyList<StraumrVariable> plain, string filter) =>
        plain.Where(variable => variable.Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
            .Select(variable => ((StraumrVariable?)variable, new ResourceRowModel(variable.Name, Preview(variable.Value))))
            .Prepend((null, new ResourceRowModel("New variable…", "Create a variable for this value")));

    private void PromptForName(StraumrWorkspaceEntry workspace, Guid requestId, ResponseQueryModel query, bool everySend) =>
        new TextPromptDialog("New variable", "Name", SuggestName(query), "Create", ValidateName,
            name => _pending = token => CreateAsync(workspace, requestId, query, everySend, name, token)).Show();

    private async Task<bool> CreateAsync(StraumrWorkspaceEntry workspace, Guid requestId, ResponseQueryModel query, bool everySend,
        string name, CancellationToken cancellationToken)
    {
        StraumrVariable created = await variables.CreateAsync(workspace, new StraumrVariable { Name = name, Value = query.Value },
            cancellationToken);
        if (!everySend)
        {
            notify(TuiCommandResultModel.Ok($"created {created.Name}"));
            return false;
        }

        return await AddCaptureAsync(workspace, requestId, query, created, cancellationToken);
    }

    private async Task<bool> ApplyAsync(StraumrWorkspaceEntry workspace, Guid requestId, ResponseQueryModel query, bool everySend,
        StraumrVariable variable, CancellationToken cancellationToken)
    {
        if (everySend)
        {
            return await AddCaptureAsync(workspace, requestId, query, variable, cancellationToken);
        }

        variable.Value = query.Value;
        await variables.SaveAsync(workspace, variable, cancellationToken);
        notify(TuiCommandResultModel.Ok($"set {variable.Name}"));
        return false;
    }

    private async Task<bool> AddCaptureAsync(StraumrWorkspaceEntry workspace, Guid requestId, ResponseQueryModel query,
        StraumrVariable variable, CancellationToken cancellationToken)
    {
        StraumrRequest request = await requests.GetAsync(workspace, requestId, false, cancellationToken);
        StraumrStoredResponse? last = request.LastResponse;
        request.Captures.Add(new ResponseCapture
        {
            VariableId = variable.Id,
            ExtractionSource = query.Source,
            Expression = query.Expression
        });
        await requests.SaveAsync(workspace, request, cancellationToken);
        if (last is not null)
        {
            await requests.StoreResponseAsync(workspace, requestId, last, cancellationToken);
        }

        notify(TuiCommandResultModel.Ok($"{request.Name} captures {variable.Name} on every send"));
        return true;
    }

    private static string Describe(ResponseQueryModel query) => query.Source switch
    {
        ExtractionSource.ResponseHeader => $"header {query.Expression}",
        ExtractionSource.Regex => $"regex {query.Expression}",
        _ => query.Expression.Length == 0 ? "the body" : query.Expression
    };

    private static string Preview(string value)
    {
        string line = value.ReplaceLineEndings(" ");
        return line.Length <= PreviewLength ? line : $"{line[..PreviewLength]}…";
    }

    private static string SuggestName(ResponseQueryModel query) => query.Source switch
    {
        ExtractionSource.ResponseHeader => query.Expression,
        ExtractionSource.Regex => RegexName,
        _ => query.Expression.Split('.', StringSplitOptions.RemoveEmptyEntries).LastOrDefault(segment => !int.TryParse(segment, out _))
             ?? RegexName
    };

    private static string? ValidateName(string name) =>
        string.IsNullOrWhiteSpace(name) ? "Enter a name." :
        name.Contains('"') ? "Names cannot contain double quotes." : null;
}
