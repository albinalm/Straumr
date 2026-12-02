using System.Text;

namespace Straumr.Console.Tui.Formatting;

internal static class MarkupFormatting
{
    public static string Plain(string markup)
    {
        var text = new StringBuilder(markup.Length);
        for (int index = 0; index < markup.Length; index++)
        {
            char character = markup[index];
            bool doubled = index + 1 < markup.Length && markup[index + 1] == character;
            if (character is '[' or ']' && doubled)
            {
                text.Append(character);
                index++;
            }
            else if (character == '[')
            {
                int end = markup.IndexOf(']', index);
                index = end < 0 ? markup.Length : end;
            }
            else
            {
                text.Append(character);
            }
        }

        return text.ToString();
    }
}
