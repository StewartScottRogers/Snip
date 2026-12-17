using System.Text;

namespace Snip.Fzf.Options;

/// <summary>
/// Splits <c>FZF_DEFAULT_OPTS</c> into arguments as fzf does: whitespace separates words, single
/// quotes keep their text as it is, double quotes keep it but for backslash escapes, and a
/// backslash outside single quotes escapes the next character.
/// </summary>
internal static class FzfShellWords
{
    /// <summary>Splits <paramref name="text"/>, or fails with <c>invalid command line string</c> on an unclosed quote.</summary>
    public static IReadOnlyList<string> Split(string text)
    {
        List<string> words = [];
        int index = 0;
        while (true)
        {
            while (index < text.Length && char.IsWhiteSpace(text[index]))
            {
                index++;
            }

            if (index == text.Length)
            {
                return words;
            }

            StringBuilder word = new();
            while (index < text.Length && !char.IsWhiteSpace(text[index]))
            {
                index = AppendPart(text, index, word);
            }

            words.Add(word.ToString());
        }
    }

    private static int AppendPart(string text, int index, StringBuilder word)
    {
        char c = text[index];
        if (c is '\'' or '"')
        {
            return AppendQuoted(text, index, word);
        }

        if (c == '\\' && index + 1 < text.Length)
        {
            word.Append(text[index + 1]);
            return index + 2;
        }

        word.Append(c);
        return index + 1;
    }

    private static int AppendQuoted(string text, int start, StringBuilder word)
    {
        char quote = text[start];
        int index = start + 1;
        while (index < text.Length && text[index] != quote)
        {
            if (IsEscapeInDoubleQuotes(text, index, quote))
            {
                index++;
            }

            word.Append(text[index]);
            index++;
        }

        if (index == text.Length)
        {
            throw new FzfOptionsException("invalid command line string");
        }

        return index + 1;
    }

    private static bool IsEscapeInDoubleQuotes(string text, int index, char quote) =>
        quote == '"' && text[index] == '\\' && index + 1 < text.Length;
}
