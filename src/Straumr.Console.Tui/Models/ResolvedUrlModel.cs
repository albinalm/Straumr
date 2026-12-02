namespace Straumr.Console.Tui.Models;

internal sealed record ResolvedUrlModel(Guid RequestId, string Url, IReadOnlyList<(string Name, bool IsSecret)> Unresolved);
