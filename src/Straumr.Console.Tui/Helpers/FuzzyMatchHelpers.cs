namespace Straumr.Console.Tui.Helpers;

internal static class FuzzyMatchHelpers
{
    public const int NoMatch = -1;

    private const int Prefix = 0;
    private const int WordStart = 1;
    private const int Substring = 2;
    private const int Subsequence = 3;

    public static int Rank(string candidate, string query)
    {
        if (query.Length == 0 || candidate.StartsWith(query, StringComparison.OrdinalIgnoreCase))
        {
            return Prefix;
        }

        int index = candidate.IndexOf(query, StringComparison.OrdinalIgnoreCase);
        if (index > 0)
        {
            return char.IsLetterOrDigit(candidate[index - 1]) ? Substring : WordStart;
        }

        return IsSubsequence(candidate, query) ? Subsequence : NoMatch;
    }

    public static int RankFields(string query, params string?[] fields)
    {
        for (int field = 0; field < fields.Length; field++)
        {
            if (fields[field] is { } text && Rank(text, query) is var rank and not NoMatch)
            {
                return field * (Subsequence + 1) + rank;
            }
        }

        return NoMatch;
    }

    private static bool IsSubsequence(string candidate, string query)
    {
        int position = 0;
        foreach (char character in candidate)
        {
            if (char.ToUpperInvariant(character) == char.ToUpperInvariant(query[position]) && ++position == query.Length)
            {
                return true;
            }
        }

        return false;
    }
}
