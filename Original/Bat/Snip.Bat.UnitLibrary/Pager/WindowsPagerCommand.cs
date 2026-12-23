using System.Text;

namespace Snip.Bat.Pager;

/// <summary>Splits a pager command into words as bat does on Windows (<c>split_command_windows</c>, src/pager.rs):
/// single and double quotes group words, and a backslash is an ordinary character.</summary>
internal sealed class WindowsPagerCommand
{
    private const char NoQuote = '\0';

    private readonly List<string> words = [];
    private readonly StringBuilder word = new();
    private bool inWord;
    private char openQuote = NoQuote;

    private WindowsPagerCommand()
    {
    }

    /// <summary>Splits a command.</summary>
    /// <param name="command">The command.</param>
    /// <param name="words">The program and its arguments.</param>
    /// <returns><see langword="false"/> when a quote is left open.</returns>
    public static bool TrySplit(string command, out List<string> words)
    {
        WindowsPagerCommand split = new();
        foreach (char character in command)
        {
            split.Read(character);
        }

        split.EndWord();
        words = split.words;
        return split.openQuote == NoQuote;
    }

    private void Read(char character)
    {
        if (openQuote != NoQuote)
        {
            ReadQuoted(character);
        }
        else if (char.IsWhiteSpace(character))
        {
            EndWord();
        }
        else
        {
            ReadUnquoted(character);
        }
    }

    private void ReadQuoted(char character)
    {
        if (character == openQuote)
        {
            openQuote = NoQuote;
        }
        else
        {
            word.Append(character);
        }
    }

    private void ReadUnquoted(char character)
    {
        inWord = true;
        if (character is '"' or '\'')
        {
            openQuote = character;
        }
        else
        {
            word.Append(character);
        }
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
