namespace Straumr.Console.Tui.Formatting;

internal static class UrlFormatting
{
    private const string SchemeSeparator = "://";
    private const string ReferenceStart = "{{";
    private const string ReferenceEnd = "}}";

    public static string Path(string uri)
    {
        int scheme = uri.IndexOf(SchemeSeparator, StringComparison.Ordinal);
        int reference = uri.StartsWith(ReferenceStart, StringComparison.Ordinal)
            ? uri.IndexOf(ReferenceEnd, StringComparison.Ordinal)
            : -1;
        int start = scheme >= 0 ? scheme + SchemeSeparator.Length : reference >= 0 ? reference + ReferenceEnd.Length : 0;
        int slash = uri.IndexOf('/', start);
        return slash >= 0 ? uri[slash..] : start > 0 ? "/" : uri;
    }
}
