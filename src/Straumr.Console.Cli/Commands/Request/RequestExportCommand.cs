using System.Text.Json;
using JetBrains.Annotations;
using Spectre.Console;
using Spectre.Console.Cli;
using Straumr.Console.Cli.Infrastructure;
using Straumr.Console.Cli.Models;
using Straumr.Core.Enums;
using Straumr.Core.Exceptions;
using Straumr.Core.Helpers;
using Straumr.Core.Models;
using Straumr.Core.Services.Interfaces;
using static Straumr.Console.Cli.Helpers.ConsoleHelpers;
using static Straumr.Console.Cli.Commands.Request.RequestCommandHelpers;

namespace Straumr.Console.Cli.Commands.Request;

[UsedImplicitly]
public sealed class RequestExportCommand(
    IStraumrStateService stateService,
    IStraumrWorkspaceService workspaceService,
    IStraumrRequestService requestService,
    IInteractiveConsole interactiveConsole)
    : AsyncCommand<RequestExportCommandSettings>
{
    private const string LeaveOut = "No, leave them as placeholders";
    private const string Include = "Yes, write the values into the command";

    public override async Task<int> ExecuteAsync(CommandContext context, RequestExportCommandSettings settings,
        CancellationToken cancellation)
    {
        StraumrWorkspaceEntry? workspaceEntry = stateService.State.CurrentWorkspace;
        if (settings.Workspace is not null)
        {
            workspaceEntry = await ResolveWorkspaceEntryAsync(settings.Workspace, workspaceService);
            if (workspaceEntry is null)
            {
                WriteError($"Workspace not found: {settings.Workspace}", settings.Json);
                return 1;
            }
        }

        if (workspaceEntry is null)
        {
            WriteError("No workspace loaded. Please load a workspace using 'workspace use <name>'", settings.Json);
            return 1;
        }

        try
        {
            StraumrRequest request = await GetRequestAsync(requestService, workspaceEntry, settings.Identifier, cancellationToken: cancellation);
            RequestExportFormat format = RequestExportHelpers.Parse(settings.Format) ?? RequestExportFormat.Curl;
            bool referencesSecrets = RequestExportHelpers.ReferencesSecrets(request);
            bool ask = referencesSecrets && !settings.IncludeSecrets && !settings.NoSecrets && !settings.Json &&
                       !System.Console.IsInputRedirected && !System.Console.IsOutputRedirected;
            bool includeSecrets = settings.IncludeSecrets;
            if (ask)
            {
                string? answer = interactiveConsole.Select(
                    $"[bold]{Markup.Escape(request.Name)}[/] uses secrets or auth credentials. Include their values in the exported command?",
                    [LeaveOut, Include], enableFilter: false);
                if (answer is null)
                {
                    System.Console.Error.WriteLine("Export cancelled.");
                    return 1;
                }

                includeSecrets = answer == Include;
            }

            RequestExportModel export = await requestService.ExportAsync(workspaceEntry, request, format, includeSecrets, cancellation);
            List<string> warnings = [.. export.Warnings];
            if (referencesSecrets && !includeSecrets && !settings.NoSecrets && !ask)
            {
                warnings.Add("Secrets and auth credentials were left as placeholders; pass --include-secrets to write them into the command.");
            }

            string? path = settings.OutputFile is { } output ? Path.GetFullPath(output) : null;
            if (path is not null)
            {
                await File.WriteAllTextAsync(path, export.Command + "\n", cancellation);
            }

            if (settings.Json)
            {
                var result = new RequestExportResult(RequestExportHelpers.Label(format), includeSecrets, export.Command, path, warnings);
                System.Console.WriteLine(JsonSerializer.Serialize(result, CliJsonContext.Relaxed.RequestExportResult));
                return 0;
            }

            if (path is null)
            {
                System.Console.WriteLine(export.Command);
            }
            else
            {
                AnsiConsole.MarkupLine(
                    $"[green]Exported[/] [bold]{Markup.Escape(request.Name)}[/] as {RequestExportHelpers.Label(format)} to {Markup.Escape(path)}");
            }

            foreach (string warning in warnings)
            {
                System.Console.Error.WriteLine($"Warning: {warning}");
            }

            return 0;
        }
        catch (StraumrException ex)
        {
            WriteError(ex.Message, settings.Json);
            return ex.Reason is StraumrError.MissingEntry or StraumrError.EntryNotFound ? 1 : -1;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            WriteError(ex.Message, settings.Json);
            return -1;
        }
    }
}
