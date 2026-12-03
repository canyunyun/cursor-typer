using System.Globalization;
using System.Text;

namespace CursorTyper;

internal sealed record InputPiece(string Text, bool IsLineBreak);

internal static class TextPreparation
{
    public static List<InputPiece> Prepare(string source, NewlineMode newlineMode)
    {
        var normalized = Normalize(source);
        if (newlineMode == NewlineMode.Space)
        {
            normalized = normalized.Replace('\n', ' ');
        }

        var pieces = new List<InputPiece>();
        var enumerator = StringInfo.GetTextElementEnumerator(normalized);
        while (enumerator.MoveNext())
        {
            var element = enumerator.GetTextElement();
            pieces.Add(new InputPiece(element, element == "\n"));
        }

        return pieces;
    }

    public static int CountTextElements(string text)
    {
        return StringInfo.ParseCombiningCharacters(text).Length;
    }

    private static string Normalize(string source)
    {
        var builder = new StringBuilder(source.Length);
        for (var index = 0; index < source.Length; index++)
        {
            var character = source[index];
            if (character == '\r')
            {
                if (index + 1 < source.Length && source[index + 1] == '\n')
                {
                    index++;
                }

                builder.Append('\n');
                continue;
            }

            if (character == '\t')
            {
                builder.Append("    ");
                continue;
            }

            if (char.IsControl(character) && character != '\n')
            {
                continue;
            }

            builder.Append(character);
        }

        return builder.ToString();
    }
}
