using System.Text;

namespace Snip.Jq.Builtins.Strings.Oniguruma;

/// <summary>
/// Translates a bracketed character class of an Oniguruma pattern: escapes as inside a class, POSIX brackets
/// (<c>[:alpha:]</c>, <c>[:^alpha:]</c> alone) as Unicode category sets, and <c>[</c> kept literal, since Perl_NG
/// syntax nests no classes and .NET would read <c>-[</c> as a subtraction.
/// </summary>
/// <param name="reader">The pattern being read.</param>
/// <param name="writer">The .NET pattern being written.</param>
/// <param name="escapes">The translation of escapes.</param>
internal sealed class JqPatternClasses(JqPatternReader reader, JqPatternWriter writer, JqPatternEscapes escapes)
{
    /// <summary>Translates a class, the <c>[</c> already read.</summary>
    public void Translate()
    {
        string negation = reader.TryTake('^') ? "^" : string.Empty;
        if (!TryNegatedPosixClass(negation.Length > 0))
        {
            writer.Atom($"[{negation}{Members()}]");
        }
    }

    private string Members()
    {
        StringBuilder members = new(reader.TryTake(']') ? "\\]" : string.Empty);
        for (char member = Next(); member != ']'; member = Next())
        {
            members.Append(Member(member));
        }

        return members.ToString();
    }

    private string Member(char member) => member switch
    {
        '\\' => escapes.TranslateInClass(),
        '[' => Bracket(),
        _ => member.ToString(),
    };

    private char Next() => reader.AtEnd ? throw JqRegexFailure.Of("premature end of char-class") : reader.Next();

    private bool TryNegatedPosixClass(bool negated)
    {
        string opening = reader.PeekWhile(_ => true, 0, 3);
        int length = opening == "[:^" ? PosixBracketLength(1) : 0;
        if (length == 0 || reader.Peek(length) != ']')
        {
            return false;
        }

        string set = JqPatternProperties.PosixBracket(TakePosixName(length)[1..]);
        reader.Next();
        writer.Atom($"[{(negated ? string.Empty : "^")}{set}]");
        return true;
    }

    private string Bracket()
    {
        int length = PosixBracketLength(0);
        if (length == 0)
        {
            return "\\[";
        }

        string name = TakePosixName(length);
        return name.StartsWith('^')
            ? throw JqRegexFailure.Of("snip cannot combine a negated POSIX bracket with other class members")
            : JqPatternProperties.PosixBracket(name);
    }

    private int PosixBracketLength(int offset)
    {
        if (reader.Peek(offset) != ':')
        {
            return 0;
        }

        int nameStart = offset + 1 + (reader.Peek(offset + 1) == '^' ? 1 : 0);
        int end = nameStart + reader.PeekWhile(JqCharacterTests.Letter, nameStart).Length;
        return reader.PeekWhile(_ => true, end, 2) == ":]" ? end + 2 : 0;
    }

    private string TakePosixName(int length)
    {
        string bracket = reader.TakeWhile(_ => true, length);
        int open = bracket.IndexOf(':', StringComparison.Ordinal);
        return bracket[(open + 1)..^2];
    }
}
