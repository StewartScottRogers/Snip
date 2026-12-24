using System.Text;

namespace Snip.Miller.Options;

/// <summary>
/// Splits text into words as a POSIX shell would, without expansion: the
/// <c>go-shellquote</c> rules Miller's <c>-s</c> uses, and on Windows its whole command line. Spaces, tabs and newlines separate
/// words; single quotes keep everything; double quotes let a backslash escape only
/// <c>$</c>, backquote, <c>"</c>, backslash and newline; a backslash outside quotes escapes
/// the next character, and a backslash-newline joins lines.
/// </summary>
public sealed class MillerShellWords
{
    private const string WordSeparators = " \t\n";

    private const string QuoteCharacters = "'\"\\";

    private const string DoubleQuoteEscapes = "$`\"\\\n";

    private readonly string text;
    private readonly List<string> words = [];
    private readonly StringBuilder word = new();
    private bool inWord;
    private int position;

    private MillerShellWords(string text) => this.text = text;

    /// <summary>Splits <paramref name="text"/> into words, or gives go-shellquote's error text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The words, up to the one with the error when there is one.</returns>
    public static (List<string> Words, string? Error) Split(string text)
    {
        MillerShellWords splitter = new(text);
        string? error = splitter.Run();
        return (splitter.words, error);
    }

    private string? Run()
    {
        while (position < text.Length)
        {
            string? error = ReadCharacter(text[position++]);
            if (error is not null)
            {
                return error;
            }
        }

        EndWord();
        return null;
    }

    private string? ReadCharacter(char c)
    {
        if (WordSeparators.Contains(c, StringComparison.Ordinal))
        {
            EndWord();
            return null;
        }

        return QuoteCharacters.IndexOf(c, StringComparison.Ordinal) switch
        {
            0 => ReadSingleQuoted(),
            1 => ReadDoubleQuoted(),
            2 => ReadEscape(),
            _ => AppendCharacter(c),
        };
    }

    private string? AppendCharacter(char c)
    {
        Append(c);
        return null;
    }

    private string? ReadEscape()
    {
        if (position >= text.Length)
        {
            return "Unterminated backslash-escape";
        }

        char next = text[position++];
        if (next != '\n')
        {
            Append(next);
        }

        return null;
    }

    private string? ReadSingleQuoted()
    {
        inWord = true;
        int close = text.IndexOf('\'', position);
        if (close < 0)
        {
            return "Unterminated single-quoted string";
        }

        word.Append(text, position, close - position);
        position = close + 1;
        return null;
    }

    private string? ReadDoubleQuoted()
    {
        inWord = true;
        while (position < text.Length)
        {
            char c = text[position++];
            if (c == '"')
            {
                return null;
            }

            if (c == '\\' && position < text.Length)
            {
                AppendDoubleQuotedEscape(text[position++]);
            }
            else
            {
                word.Append(c);
            }
        }

        return "Unterminated double-quoted string";
    }

    private void AppendDoubleQuotedEscape(char next)
    {
        if (!DoubleQuoteEscapes.Contains(next, StringComparison.Ordinal))
        {
            word.Append('\\');
        }

        if (next != '\n')
        {
            word.Append(next);
        }
    }

    private void Append(char c)
    {
        inWord = true;
        word.Append(c);
    }

    private void EndWord()
    {
        if (inWord)
        {
            words.Add(word.ToString());
            word.Clear();
            inWord = false;
        }
    }
}
