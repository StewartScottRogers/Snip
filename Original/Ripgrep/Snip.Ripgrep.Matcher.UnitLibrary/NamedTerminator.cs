namespace Snip.Ripgrep.Matcher;

/// <summary>
/// What ripgrep asks about a pattern and the characters that end a line: whether it names one, which is refused line by line,
/// and whether it may match one, without which <c>-U</c> searches line by line all the same.
/// </summary>
internal static class NamedTerminator
{
    /// <summary>ripgrep's refusal of a pattern some part of which matches nothing but a line terminator.</summary>
    /// <param name="atoms">The pattern's parts.</param>
    /// <param name="terminator">What ends a line.</param>
    /// <returns>Its whole error text; null when the pattern is not refused.</returns>
    public static string? Refusal(IReadOnlyCollection<PatternAtom> atoms, LineTerminator terminator)
    {
        string removed = string.Empty;
        foreach (char character in CharactersOf(terminator))
        {
            // ripgrep takes the characters out of every class one after the other, and refuses a class left empty.
            removed += character;
            if (atoms.Any(atom => atom.MatchesOneOf(character.ToString()) && !atom.MatchesOneOf(EveryCharacterBut(removed))))
            {
                return ErrorText(character);
            }
        }

        return null;
    }

    /// <summary>Whether a match may hold the character that ends a line. As in ripgrep, any anchor counts as matching a line feed.</summary>
    /// <param name="atoms">The pattern's parts.</param>
    /// <param name="terminator">What ends a line.</param>
    public static bool MayMatch(IReadOnlyCollection<PatternAtom> atoms, LineTerminator terminator)
    {
        char last = CharactersOf(terminator)[^1];
        return atoms.Any(atom => atom.IsAnchor ? last == '\n' : atom.MatchesOneOf(last.ToString()));
    }

    private static string EveryCharacterBut(string removed) =>
        string.Concat(Enumerable.Range(0, char.MaxValue + 1).Select(code => (char)code).Except(removed));

    private static string CharactersOf(LineTerminator terminator) => terminator switch
    {
        LineTerminator.Nul => "\0",
        LineTerminator.CarriageReturnLineFeed => "\r\n",
        _ => "\n",
    };

    private static string ErrorText(char character)
    {
        string escape = character switch
        {
            '\0' => "\\0",
            '\r' => "\\r",
            _ => "\\n",
        };
        return $"rg: the literal \"{escape}\" is not allowed in a regex\n\nConsider enabling multiline mode with the --multiline flag (or -U for short).\n"
            + "When multiline mode is enabled, new line characters can be matched.\n";
    }
}
