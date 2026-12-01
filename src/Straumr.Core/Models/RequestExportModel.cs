namespace Straumr.Core.Models;

public sealed record RequestExportModel(RequestExportFormat Format, string Command, IReadOnlyList<string> Warnings);
