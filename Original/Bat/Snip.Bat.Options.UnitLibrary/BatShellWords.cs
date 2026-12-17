using System.Text;

namespace Snip.Bat.Options;

/// <summary>Splits a line into words the way the shell-words crate does for bat's config file and BAT_OPTS: quotes, backslashes and # comments.</summary>
internal static class BatShellWords
{
    private enum State
    {
        Delimiter,
        Backslash,
        Unquoted,
        UnquotedBackslash,
        SingleQuoted,
        DoubleQuoted,
        DoubleQuotedBackslash,
        Comment,
    }

    /// <summary>Splits a line into words.</summary>
    /// <param name="line">The line.</param>
    /// <param name="words">The words.</param>
    /// <returns>False when a quote or a backslash inside double quotes is left open.</returns>
    public static bool TrySplit(string line, out List<string> words)
    {
        words = [];
        StringBuilder word = new();
        State state = State.Delimiter;
        foreach (char character in line)
        {
            state = Step(state, character, word, words);
        }

        return Finish(state, word, words);
    }

    private static State Step(State state, char character, StringBuilder word, List<string> words) => state switch
    {
        State.Delimiter => StartWord(character, word),
        State.Unquoted => InWord(character, word, words),
        State.Comment => character == '\n' ? State.Delimiter : State.Comment,
        _ => StepEscapedOrQuoted(state, character, word),
    };

    private static State StepEscapedOrQuoted(State state, char character, StringBuilder word) => state switch
    {
        State.SingleQuoted => character == '\'' ? State.Unquoted : Push(word, character, State.SingleQuoted),
        State.DoubleQuoted => InDoubleQuotes(character, word),
        State.DoubleQuotedBackslash => EscapedInDoubleQuotes(character, word),
        _ => Escaped(state, character, word),
    };

    private static bool IsBlank(char character) => character is ' ' or '\t' or '\n';

    private static State StartWord(char character, StringBuilder word)
    {
        if (IsBlank(character))
        {
            return State.Delimiter;
        }

        return character == '#' ? State.Comment : Opening(character, word, State.Backslash);
    }

    private static State InWord(char character, StringBuilder word, List<string> words)
    {
        if (!IsBlank(character))
        {
            return Opening(character, word, State.UnquotedBackslash);
        }

        words.Add(word.ToString());
        word.Clear();
        return State.Delimiter;
    }

    private static State Opening(char character, StringBuilder word, State backslash) => character switch
    {
        '\'' => State.SingleQuoted,
        '"' => State.DoubleQuoted,
        '\\' => backslash,
        _ => Push(word, character, State.Unquoted),
    };

    private static State Escaped(State state, char character, StringBuilder word)
    {
        if (character == '\n')
        {
            return state == State.Backslash ? State.Delimiter : State.Unquoted;
        }

        return Push(word, character, State.Unquoted);
    }

    private static State InDoubleQuotes(char character, StringBuilder word) => character switch
    {
        '"' => State.Unquoted,
        '\\' => State.DoubleQuotedBackslash,
        _ => Push(word, character, State.DoubleQuoted),
    };

    private static State EscapedInDoubleQuotes(char character, StringBuilder word)
    {
        if (character == '\n')
        {
            return State.DoubleQuoted;
        }

        return Push("$`\"\\".Contains(character) ? word : word.Append('\\'), character, State.DoubleQuoted);
    }

    private static State Push(StringBuilder word, char character, State next)
    {
        word.Append(character);
        return next;
    }

    private static bool Finish(State state, StringBuilder word, List<string> words)
    {
        switch (state)
        {
            case State.SingleQuoted or State.DoubleQuoted or State.DoubleQuotedBackslash:
                return false;
            case State.Backslash or State.UnquotedBackslash:
                words.Add(word.Append('\\').ToString());
                return true;
            case State.Unquoted:
                words.Add(word.ToString());
                return true;
            default:
                return true;
        }
    }
}
