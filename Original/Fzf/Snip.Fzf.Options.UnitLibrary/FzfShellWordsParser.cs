using System.Text;

namespace Snip.Fzf.Options;

/// <summary>
/// Splits a line into words as fzf 0.76.0 does for <c>FZF_DEFAULT_OPTS</c>, the file
/// <c>FZF_DEFAULT_OPTS_FILE</c> names and, on Unix, <c>--with-shell</c>. Translated from <c>Parser.Parse</c> in
/// junegunn/go-shellwords (MIT, the revision fzf 0.76.0's <c>go.mod</c> pins) with environment and backtick
/// parsing off, as fzf calls it.
/// </summary>
/// <remarks>
/// Whitespace separates words; single quotes keep their text; double quotes keep it but for
/// backslash escapes; a backslash outside single quotes escapes the next character, and <c>\t</c>
/// and <c>\n</c> become a tab and a line feed. An unquoted <c>;</c>, <c>&amp;</c>, <c>|</c>,
/// <c>&lt;</c> or <c>&gt;</c> ends the parse with the words so far (and drops a word that starts
/// with a digit before <c>&gt;</c>). An unclosed quote or a <c>(</c> not after <c>$</c> fails.
/// With comments skipped, an unquoted <c>#</c> that no word text precedes starts a comment up to the next line feed.
/// </remarks>
internal sealed class FzfShellWordsParser
{
    /// <summary>The characters that end the parse when unquoted.</summary>
    private const string OperatorCharacters = ";&|<>";

    private readonly List<string> words = [];
    private readonly StringBuilder word = new();
    private readonly bool skipsComments;
    private bool inComment;
    private bool escaped;
    private bool singleQuoted;
    private bool doubleQuoted;
    private bool backQuoted;
    private bool dollarQuoted;
    private WordState state;

    private FzfShellWordsParser(bool skipsComments) => this.skipsComments = skipsComments;

    private enum WordState
    {
        None,
        Unquoted,
        Quoted,
    }

    private enum StepResult
    {
        Continue,
        Stop,
        Fail,
    }

    private bool InAnyQuote => singleQuoted || doubleQuoted || backQuoted || dollarQuoted;

    /// <summary>Splits <paramref name="line"/>, or returns <see langword="null"/> where go-shellwords returns an error.</summary>
    /// <param name="line">The text to split.</param>
    /// <param name="skipsComments">Whether <c>#</c> starts a comment: fzf's rule for its default options, but not for <c>--with-shell</c>.</param>
    /// <returns>The words, or <see langword="null"/> when the text is not a valid command line.</returns>
    public static IReadOnlyList<string>? Parse(string line, bool skipsComments) => new FzfShellWordsParser(skipsComments).Run(line);

    private static bool IsSpace(char c) => c is ' ' or '\t' or '\r' or '\n';

    private IReadOnlyList<string>? Run(string line)
    {
        if (Feed(line) == StepResult.Fail)
        {
            return null;
        }

        if (state != WordState.None)
        {
            words.Add(word.ToString());
        }

        return escaped || InAnyQuote ? null : words;
    }

    private StepResult Feed(string line)
    {
        foreach (char c in line)
        {
            StepResult result = Accept(c);
            if (result != StepResult.Continue)
            {
                return result;
            }
        }

        return StepResult.Continue;
    }

    private StepResult Accept(char c)
    {
        if (inComment)
        {
            inComment = c != '\n';
            return StepResult.Continue;
        }

        if (escaped)
        {
            AppendEscaped(c);
            return StepResult.Continue;
        }

        if (c == '\\')
        {
            AcceptBackslash();
            return StepResult.Continue;
        }

        if (IsSpace(c))
        {
            AcceptSpace(c);
            return StepResult.Continue;
        }

        return AcceptOther(c);
    }

    private void AppendEscaped(char c)
    {
        word.Append(c switch
        {
            't' => '\t',
            'n' => '\n',
            _ => c,
        });
        escaped = false;
        state = WordState.Unquoted;
    }

    private void AcceptBackslash()
    {
        if (singleQuoted)
        {
            word.Append('\\');
        }
        else
        {
            escaped = true;
        }
    }

    private void AcceptSpace(char c)
    {
        if (InAnyQuote)
        {
            word.Append(c);
        }
        else if (state != WordState.None)
        {
            words.Add(word.ToString());
            word.Clear();
            state = WordState.None;
        }
    }

    private StepResult AcceptOther(char c)
    {
        if (StartsComment(c))
        {
            inComment = true;
            return StepResult.Continue;
        }

        StepResult? result = AcceptSpecial(c);
        if (result is not null)
        {
            return result.Value;
        }

        ToggleBackQuote(c);
        ToggleDollarQuote(c);
        state = WordState.Unquoted;
        word.Append(c);
        return StepResult.Continue;
    }

    private bool StartsComment(char c) =>
        skipsComments && c == '#' && word.Length == 0 && !singleQuoted && !doubleQuoted;

    private StepResult? AcceptSpecial(char c) => c switch
    {
        '"' => ToggleDoubleQuote(),
        '\'' => ToggleSingleQuote(),
        '(' => AcceptOpenParenthesis(),
        _ => OperatorCharacters.Contains(c, StringComparison.Ordinal) ? AcceptOperator(c) : null,
    };

    private StepResult? ToggleDoubleQuote()
    {
        if (singleQuoted || dollarQuoted)
        {
            return null;
        }

        if (doubleQuoted)
        {
            state = WordState.Quoted;
        }

        doubleQuoted = !doubleQuoted;
        return StepResult.Continue;
    }

    private StepResult? ToggleSingleQuote()
    {
        if (doubleQuoted || dollarQuoted)
        {
            return null;
        }

        if (singleQuoted)
        {
            state = WordState.Quoted;
        }

        singleQuoted = !singleQuoted;
        return StepResult.Continue;
    }

    private StepResult? AcceptOpenParenthesis()
    {
        if (singleQuoted || doubleQuoted || backQuoted)
        {
            return null;
        }

        return OpenDollarQuote();
    }

    private StepResult OpenDollarQuote()
    {
        if (dollarQuoted || word.Length == 0 || word[^1] != '$')
        {
            return StepResult.Fail;
        }

        dollarQuoted = true;
        word.Append('(');
        return StepResult.Continue;
    }

    private StepResult? AcceptOperator(char c)
    {
        if (InAnyQuote)
        {
            return null;
        }

        if (c == '>' && word.Length > 0 && char.IsAsciiDigit(word[0]))
        {
            state = WordState.None;
        }

        return StepResult.Stop;
    }

    private void ToggleBackQuote(char c)
    {
        if (c == '`' && !singleQuoted && !doubleQuoted && !dollarQuoted)
        {
            backQuoted = !backQuoted;
        }
    }

    private void ToggleDollarQuote(char c)
    {
        if (c == ')' && !singleQuoted && !doubleQuoted && !backQuoted)
        {
            dollarQuoted = !dollarQuoted;
        }
    }
}
