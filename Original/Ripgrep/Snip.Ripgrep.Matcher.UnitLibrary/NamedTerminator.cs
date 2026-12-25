using Snip.DotNetRegex;
using Snip.RustRegex.Structure;

namespace Snip.Ripgrep.Matcher;

/// <summary>
/// What ripgrep asks about a pattern and the characters that end a line: whether it names one, which is refused line by line,
/// and whether it may match one, without which <c>-U</c> searches line by line all the same.
/// </summary>
internal static class NamedTerminator
{
    /// <summary>ripgrep's refusal of a pattern some part of which matches nothing but a line terminator.</summary>
    /// <param name="root">The pattern.</param>
    /// <param name="terminator">What ends a line.</param>
    /// <returns>Its whole error text; null when the pattern is not refused.</returns>
    public static string? Refuse(RustNode root, LineTerminator terminator)
    {
        string removed = string.Empty;
        foreach (char character in CharactersOf(terminator))
        {
            // ripgrep takes the characters out of every class one after the other, and refuses a class left empty.
            removed += character;
            if (Names(root, character, removed))
            {
                return ErrorText(character);
            }
        }

        return null;
    }

    /// <summary>ripgrep's refusal of a pattern some part of which matches nothing but a NUL, in files where one means that they are binary.</summary>
    /// <param name="root">The pattern.</param>
    /// <returns>Its whole error text; null when the pattern is not refused.</returns>
    public static string? RefuseNul(RustNode root) => Names(root, '\0', "\0")
        ? "rg: pattern contains \"\\0\" but it is impossible to match\n\n"
            + "Consider enabling text mode with the --text flag (or -a for short). Otherwise,\n"
            + "binary detection is enabled and matching a NUL byte is impossible.\n"
        : null;

    /// <summary>Whether a match may hold the character that ends a line. As in ripgrep, any anchor counts as matching a line feed.</summary>
    /// <param name="atoms">The pattern's parts.</param>
    /// <param name="terminator">What ends a line.</param>
    public static bool MayMatch(IReadOnlyCollection<PatternAtom> atoms, LineTerminator terminator)
    {
        char last = CharactersOf(terminator)[^1];
        return atoms.Any(atom => atom.IsAnchor ? last == '\n' : atom.MatchesOneOf(last.ToString()));
    }

    // A class that matches nothing at all, such as [^\s\S], is not refused.
    private static bool Names(RustNode node, char character, string removed) => node switch
    {
        RustLiteral literal => literal.Text.Contains(character, StringComparison.Ordinal),

        // Only a set of few ranges can be left empty, and a pattern can hold a large one very many times.
        RustClass one => one.Set.Ranges.Count <= removed.Length && one.Set.Contains(character) && one.Set.Without(removed).IsEmpty,
        _ => node.Parts.Any(part => Names(part, character, removed)),
    };

    /// <summary>The characters that end a line, in the order ripgrep takes them out of a pattern.</summary>
    /// <param name="terminator">What ends a line.</param>
    public static string CharactersOf(LineTerminator terminator) => terminator switch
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
