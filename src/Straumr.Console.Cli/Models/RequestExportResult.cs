namespace Straumr.Console.Cli.Models;

public record RequestExportResult(string Format, bool IncludesSecrets, string Command, string? Path, IReadOnlyList<string> Warnings);
