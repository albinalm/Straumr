using System.ComponentModel;
using JetBrains.Annotations;
using Spectre.Console;
using Spectre.Console.Cli;
using Straumr.Core.Helpers;

namespace Straumr.Console.Cli.Commands.Request;

[UsedImplicitly]
public sealed class RequestExportCommandSettings : CommandSettings
{
    [CommandArgument(0, "<Name or ID>")]
    [Description("Name or ID of the request to export")]
    public required string Identifier { get; set; }

    [CommandOption("-f|--format")]
    [Description("Command to export as: curl, wget, or powershell (default: curl)")]
    public string? Format { get; [UsedImplicitly] set; }

    [CommandOption("--include-secrets")]
    [Description("Write secret values and auth credentials into the command without asking")]
    public bool IncludeSecrets { get; [UsedImplicitly] set; }

    [CommandOption("--no-secrets")]
    [Description("Leave secrets and auth credentials as placeholders without asking")]
    public bool NoSecrets { get; [UsedImplicitly] set; }

    [CommandOption("-o|--output")]
    [Description("Write the command to a file instead of standard output")]
    public string? OutputFile { get; [UsedImplicitly] set; }

    [CommandOption("-j|--json")]
    [Description("Output {Format, IncludesSecrets, Command, Path, Warnings} as JSON")]
    public bool Json { get; [UsedImplicitly] set; }

    [CommandOption("-w|--workspace")]
    [Description("Target workspace name or ID (overrides the current workspace for this command)")]
    public string? Workspace { get; [UsedImplicitly] set; }

    public override ValidationResult Validate() =>
        IncludeSecrets && NoSecrets ? ValidationResult.Error("--include-secrets and --no-secrets cannot be combined") :
        Format is not null && RequestExportHelpers.Parse(Format) is null ? ValidationResult.Error($"Unknown export format: {Format}. Use curl, wget, or powershell.") :
        ValidationResult.Success();
}
