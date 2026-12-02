using System.Text;
using System.Text.RegularExpressions;
using XenoAtom.Terminal.UI;
using XenoAtom.Terminal.UI.Text;

namespace Straumr.Console.Tui.Formatting;

internal static class ReferenceUrlFormatting
{
    private static readonly Regex Warning = new(@"^(?<kind>Variable|Secret) '(?<name>.+)' could not be resolved\.$", RegexOptions.Compiled);
    private static readonly Regex Reference = new(@"\{\{(?<secret>\s*secret:)?(?<name>[^{}]+)\}\}", RegexOptions.Compiled);

    public static IReadOnlyList<(string Name, bool IsSecret)> Unresolved(IEnumerable<string> warnings) =>
        warnings.Select(warning => Warning.Match(warning))
            .Where(match => match.Success)
            .Select(match => (match.Groups["name"].Value.Trim(), match.Groups["kind"].Value == "Secret"))
            .ToList();

    public static (string Text, StyledRun[] Runs) Display(string uri, IReadOnlyList<(string Name, bool IsSecret)> unresolved)
    {
        var text = new StringBuilder();
        List<StyledRun> runs = [];
        int last = 0;
        foreach (Match match in Reference.Matches(uri))
        {
            Append(uri[last..match.Index], StraumrStyleService.CodePlain);
            bool secret = match.Groups["secret"].Success;
            string name = match.Groups["name"].Value;
            bool missing = unresolved.Any(reference =>
                reference.IsSecret == secret && reference.Name.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase));
            Append(secret ? $"{{{name}}}" : match.Value, missing ? StraumrStyleService.UnresolvedReference : StraumrStyleService.CodePlain);
            last = match.Index + match.Length;
        }

        Append(uri[last..], StraumrStyleService.CodePlain);
        return (text.ToString(), runs.ToArray());

        void Append(string part, Style style)
        {
            if (part.Length == 0)
            {
                return;
            }

            runs.Add(new StyledRun(text.Length, part.Length, style));
            text.Append(part);
        }
    }
}
