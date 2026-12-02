using XenoAtom.Terminal.UI.Text;

namespace Straumr.Console.Tui.Formatting;

internal static class LineDiff
{
    private const int MaxEdits = 1000;
    private const string AddedPrefix = "+ ";
    private const string RemovedPrefix = "- ";
    private const string SamePrefix = "  ";

    public static string Text(string before, string after) => string.Join('\n', Lines(Split(before), Split(after)));

    public static StyledRun[] Highlight(string line) =>
        line.Length == 0
            ? []
            : [new StyledRun(0, line.Length, line[0] switch
            {
                '+' => StraumrStyleService.DiffAdded,
                '-' => StraumrStyleService.DiffRemoved,
                _ => StraumrStyleService.CodePlain
            })];

    public static IReadOnlyList<(char Mark, KeyValuePair<string, string> Header)> Headers(
        IReadOnlyList<KeyValuePair<string, string>> before,
        IReadOnlyList<KeyValuePair<string, string>> after)
    {
        HashSet<(string, string)> old = [.. before.Select(header => (header.Key, header.Value))];
        HashSet<(string, string)> current = [.. after.Select(header => (header.Key, header.Value))];
        return before.Where(header => !current.Contains((header.Key, header.Value))).Select(header => ('-', header))
            .Concat(after.Select(header => (old.Contains((header.Key, header.Value)) ? ' ' : '+', header)))
            .OrderBy(row => row.Item2.Key, StringComparer.OrdinalIgnoreCase)
            .ThenBy(row => row.Item1 == '+')
            .Select(row => (row.Item1, row.Item2))
            .ToList();
    }

    private static string[] Split(string text) => text.Replace("\r", string.Empty).Split('\n');

    private static List<string> Lines(string[] before, string[] after)
    {
        int prefix = 0;
        while (prefix < before.Length && prefix < after.Length && before[prefix] == after[prefix])
        {
            prefix++;
        }

        int suffix = 0;
        while (suffix < before.Length - prefix && suffix < after.Length - prefix &&
               before[before.Length - 1 - suffix] == after[after.Length - 1 - suffix])
        {
            suffix++;
        }

        List<string> result = new(before.Length + after.Length);
        result.AddRange(before.Take(prefix).Select(line => SamePrefix + line));
        Middle(before[prefix..(before.Length - suffix)], after[prefix..(after.Length - suffix)], result);
        result.AddRange(before.Skip(before.Length - suffix).Select(line => SamePrefix + line));
        return result;
    }

    private static void Middle(string[] before, string[] after, List<string> result)
    {
        int n = before.Length;
        int m = after.Length;
        int max = n + m;
        int offset = max + 1;
        var v = new int[2 * max + 3];
        List<int[]> trace = [];
        for (int d = 0; d <= Math.Min(max, MaxEdits); d++)
        {
            trace.Add(v[(offset - d - 1)..(offset + d + 2)]);
            for (int k = -d; k <= d; k += 2)
            {
                int x = k == -d || k != d && v[offset + k - 1] < v[offset + k + 1] ? v[offset + k + 1] : v[offset + k - 1] + 1;
                int y = x - k;
                while (x < n && y < m && before[x] == after[y])
                {
                    x++;
                    y++;
                }

                v[offset + k] = x;
                if (x >= n && y >= m)
                {
                    result.AddRange(Backtrack(trace, before, after));
                    return;
                }
            }
        }

        result.AddRange(before.Select(line => RemovedPrefix + line));
        result.AddRange(after.Select(line => AddedPrefix + line));
    }

    private static IEnumerable<string> Backtrack(List<int[]> trace, string[] before, string[] after)
    {
        var lines = new List<string>();
        int x = before.Length;
        int y = after.Length;
        for (int d = trace.Count - 1; d >= 0; d--)
        {
            int[] v = trace[d];
            int At(int index) => v[index + d + 1];
            int k = x - y;
            int previousK = k == -d || k != d && At(k - 1) < At(k + 1) ? k + 1 : k - 1;
            int previousX = At(previousK);
            int previousY = previousX - previousK;
            while (x > previousX && y > previousY)
            {
                lines.Add(SamePrefix + before[--x]);
                y--;
            }

            if (d == 0)
            {
                break;
            }

            if (x == previousX)
            {
                lines.Add(AddedPrefix + after[previousY]);
            }
            else
            {
                lines.Add(RemovedPrefix + before[previousX]);
            }

            (x, y) = (previousX, previousY);
        }

        lines.Reverse();
        return lines;
    }
}
