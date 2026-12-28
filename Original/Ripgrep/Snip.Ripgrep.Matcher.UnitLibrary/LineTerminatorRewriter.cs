using System.Text;
using Snip.DotNetRegex;
using Snip.RustRegex;

namespace Snip.Ripgrep.Matcher;

/// <summary>
/// Rewrites a .NET expression so that its parts treat what ends a line as ripgrep's do. <c>^</c> and <c>$</c> match at what ends a line, or
/// under <c>(?-m)</c> at the ends of the text alone. Under <c>--crlf</c> <c>.</c> matches neither a carriage return nor a line feed and, line by line, no other part does either.
/// </summary>
/// <param name="terminator">What <c>^</c> and <c>$</c> take for the end of a line.</param>
/// <param name="isDotAll">Whether <c>.</c> matches what ends a line at the start of the expression.</param>
/// <param name="acrossLines">Whether a match may cross lines (<c>-U</c>).</param>
/// <param name="looksBesideNuls">Whether a record is searched with the NULs around it, so that <c>^</c> and <c>$</c> for a NUL look for them.</param>
internal sealed class LineTerminatorRewriter(LineTerminator terminator, bool isDotAll, bool acrossLines, bool looksBesideNuls = false)
{
    private const string TextStart = "\\A";
    private const string TextEnd = "\\z";

    private bool HasCarriageReturn => terminator == LineTerminator.CarriageReturnLineFeed;

    /// <summary>Rewrites an expression.</summary>
    /// <param name="expression">A valid .NET expression, as <see cref="RustRegex.RustRegexTranslator"/> writes them.</param>
    public string Rewrite(string expression)
    {
        StringBuilder output = new();
        foreach (PatternToken token in PatternAtomReader.ReadTokens(expression, isDotAll))
        {
            output.Append(token.Atom is PatternAtom atom ? RewriteAtom(atom) : token.Text);
        }

        return output.ToString();
    }

    private string RewriteAtom(PatternAtom atom) => atom.Text switch
    {
        "^" => RewriteStart(atom),
        "$" => RewriteEnd(atom),
        _ => HasCarriageReturn && !atom.IsAnchor ? LeaveOutLineEnds(atom) : atom.Text,
    };

    private string RewriteStart(PatternAtom anchor) => anchor.IsWholeTextAnchor ? TextStart : LineStart();

    private string RewriteEnd(PatternAtom anchor) => anchor.IsWholeTextAnchor ? TextEnd : LineEnd();

    // In a group, since a repetition may follow.
    private string LineStart() => terminator switch
    {
        LineTerminator.CarriageReturnLineFeed => "(?:(?<=\\A|[\\r\\n])(?!(?<=\\r)\\n))",
        LineTerminator.Nul => looksBesideNuls ? "(?<![^\\x00])" : TextStart,
        _ => "^",
    };

    private string LineEnd() => terminator switch
    {
        LineTerminator.CarriageReturnLineFeed => "(?:(?=\\z|[\\r\\n])(?!(?<=\\r)\\n))",
        LineTerminator.Nul => looksBesideNuls ? "(?![^\\x00])" : TextEnd,
        _ => "$",
    };

    private string LeaveOutLineEnds(PatternAtom atom)
    {
        if (atom.Text == ".")
        {
            return acrossLines && atom.IsDotAll ? atom.Text : "[^\\r\\n]";
        }

        return !acrossLines && atom.MatchesOneOf("\r\n") ? ClassSubtraction.LeaveOut(atom.Text, "\\r\\n") : atom.Text;
    }
}
