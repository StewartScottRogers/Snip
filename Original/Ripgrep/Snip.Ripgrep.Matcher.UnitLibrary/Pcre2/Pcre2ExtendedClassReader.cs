using Snip.RustRegex.Structure;

namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>
/// Reads an extended class, <c>(?[...])</c>, as rg 16.0.0 was measured to: classes, escapes and parentheses with <c>!</c> before one, <c>&amp;</c> between
/// two, and after that <c>+</c>, <c>|</c>, <c>-</c> and <c>^</c> from left to right. Spaces and tabs mean nothing. It comes to one class.
/// </summary>
/// <param name="cursor">Where the pattern is read.</param>
/// <param name="classes">Reads the classes and escapes in it.</param>
internal sealed class Pcre2ExtendedClassReader(Pcre2Cursor cursor, Pcre2ClassReader classes)
{
    /// <summary>The most parentheses inside one another; a class in brackets counts as one more.</summary>
    private const int DeepestNesting = 14;

    /// <summary>The most ranges the sets combined in one pattern may have together, so that no pattern takes long to read.</summary>
    private const long MostRanges = 4_000_000;

    private const string UnionMarks = "+|-^";
    private const string OperandMarks = "[(!";
    private const string TooDeep = "extended character class nesting is too deep";
    private const string Empty = "empty expression in extended character class";
    private const string Unexpected = "unexpected character in (?[...]) extended character class";
    private const string OperandExpected = "expected operand after operator in extended character class";
    private const string NoOperand = "unexpected operator in extended character class (no preceding operand)";
    private const string NoOperator = "unexpected expression in extended character class (no preceding operator)";
    private const string NoParenthesisAfterEnd = "terminating ] with no following closing parenthesis in (?[...]";
    private const string Unmatched = "unmatched closing parenthesis";

    private long combined;
    private int depth;
    private Pcre2Flags flags;
    private bool hasNested;

    /// <summary>Reads what follows <c>(?[</c>, with its <c>])</c>.</summary>
    /// <param name="settings">The settings where it stands.</param>
    /// <exception cref="RipgrepPatternException">PCRE2 refuses it, or its sets are too large.</exception>
    public Pcre2Character Read(Pcre2Flags settings)
    {
        flags = settings;
        depth = 0;
        hasNested = false;
        CharacterClass read = ReadExpression(afterOperator: false);
        if (!cursor.Take("]"))
        {
            throw AfterOperandFault(")");
        }

        if (!cursor.Take(")"))
        {
            throw Fault(cursor.Index, NoParenthesisAfterEnd);
        }

        // rg's PCRE2 gives no length to one with parentheses or a class in brackets in it, and so refuses it in a look-behind.
        return new Pcre2Character(read) { HasNoLength = hasNested };
    }

    private CharacterClass ReadExpression(bool afterOperator)
    {
        CharacterClass read = ReadTerm(afterOperator);
        while (UnionMarks.Contains(cursor.Current))
        {
            char mark = cursor.Pattern[cursor.Index++];
            read = Combine(mark, read, ReadTerm(afterOperator: true));
        }

        return read;
    }

    /// <summary>Reads what <c>&amp;</c> holds together.</summary>
    private CharacterClass ReadTerm(bool afterOperator)
    {
        CharacterClass read = ReadFactor(afterOperator);
        while (cursor.Take("&"))
        {
            read = Combine('&', read, ReadFactor(afterOperator: true));
        }

        return read;
    }

    /// <summary>Reads an operand with the <c>!</c> before it, and what means nothing after it.</summary>
    private CharacterClass ReadFactor(bool afterOperator)
    {
        bool isNegated = false;
        SkipNothing();
        while (cursor.Take("!"))
        {
            isNegated = !isNegated;
            afterOperator = true;
            SkipNothing();
        }

        CharacterClass operand = ReadOperand(afterOperator);
        SkipNothing();
        return isNegated ? CharacterClass.Of(Count(CharacterClass.ComplementOf(operand.Set))) : operand;
    }

    private void SkipNothing()
    {
        while (cursor.Take(" ") || cursor.Take("\t") || cursor.Take("\\E") || cursor.Take("\\Q\\E"))
        {
        }
    }

    // At the end of the pattern the cursor gives a NUL, which is refused as a character, and the refusal says that the pattern ends.
    private CharacterClass ReadOperand(bool afterOperator) => cursor.Current switch
    {
        '(' => ReadParentheses(),
        '[' => ReadBracketed(),
        '\\' => ReadEscape(),
        _ => throw OperandFault(afterOperator),
    };

    private CharacterClass ReadParentheses()
    {
        cursor.Index++;
        hasNested = true;
        cursor.Require(++depth <= DeepestNesting, TooDeep);
        CharacterClass read = ReadExpression(afterOperator: false);
        if (!cursor.Take(")"))
        {
            throw AfterOperandFault("]");
        }

        depth--;
        return read;
    }

    /// <summary>Reads a class in brackets, or a POSIX class standing alone.</summary>
    private CharacterClass ReadBracketed()
    {
        if (classes.IsAtPosix())
        {
            return classes.ReadPosix(flags);
        }

        if (depth == DeepestNesting)
        {
            throw Fault(cursor.Index + 1, TooDeep);
        }

        hasNested = true;
        return classes.Read(flags with { IsExtendedInClass = true });
    }

    private CharacterClass ReadEscape() => cursor.Take("\\Q") ? throw CharacterFault() : classes.ReadEscapeAlone(flags);

    private RipgrepPatternException Fault(int index, string reason) => new Pcre2Fault(cursor.Pattern, index, reason).ToException();

    /// <summary>The fault of what stands where an operand should.</summary>
    private RipgrepPatternException OperandFault(bool afterOperator)
    {
        if (cursor.Current is ']' or ')')
        {
            return EndFault(afterOperator);
        }

        return cursor.Current is '&' || UnionMarks.Contains(cursor.Current) ? Fault(cursor.Index + 1, NoOperand) : CharacterFault();
    }

    private RipgrepPatternException EndFault(bool afterOperator)
    {
        bool isBracket = cursor.Current == ']';
        if (isBracket && depth > 0)
        {
            return Fault(cursor.Index, Pcre2Reasons.MissingParenthesis);
        }

        cursor.Index++;
        string expected = afterOperator ? OperandExpected : Empty;
        return Fault(cursor.Index, isBracket || depth > 0 ? expected : Unmatched);
    }

    /// <summary>The fault of a character that means nothing here, or of a pattern that ends.</summary>
    private RipgrepPatternException CharacterFault()
    {
        if (cursor.IsAtEnd)
        {
            return Fault(cursor.Index, Pcre2Reasons.MissingBracket);
        }

        cursor.TakeCodePoint();
        return Fault(cursor.Index, Unexpected);
    }

    /// <summary>The fault of what follows an operand and is neither an operator nor what ends the expression here.</summary>
    /// <param name="wrongEnd">What ends the expression at the other depth.</param>
    private RipgrepPatternException AfterOperandFault(string wrongEnd)
    {
        if (cursor.IsAt(wrongEnd))
        {
            // A "]" in parentheses is refused where it stands, a ")" outside them after it.
            return depth > 0 ? Fault(cursor.Index, Pcre2Reasons.MissingParenthesis) : Fault(cursor.Index + 1, Unmatched);
        }

        return PassSecondOperand() ? Fault(cursor.Index, NoOperator) : CharacterFault();
    }

    /// <summary>Passes as much of a second operand as PCRE2 reads before it refuses it.</summary>
    /// <returns>Whether there is one; else what is next is refused as a character.</returns>
    private bool PassSecondOperand()
    {
        if (cursor.Current == '[' && classes.IsAtPosix())
        {
            classes.SkipPosix();
            return true;
        }

        if (OperandMarks.Contains(cursor.Current))
        {
            cursor.Index++;
            return true;
        }

        return PassSecondEscape();
    }

    private bool PassSecondEscape()
    {
        if (cursor.IsAt("\\Q"))
        {
            cursor.Index += 2;
            return false;
        }

        bool isEscape = cursor.Current == '\\';
        if (isEscape)
        {
            classes.ReadEscapeAlone(flags);
        }

        return isEscape;
    }

    private CharacterClass Combine(char mark, CharacterClass left, CharacterClass right)
    {
        CharacterSet first = Count(left.Set);
        CharacterSet second = Count(right.Set);
        CharacterSet result = mark switch
        {
            '&' => Both(first, second),
            '-' => Both(first, CharacterClass.ComplementOf(second)),
            '^' => Either(Both(first, CharacterClass.ComplementOf(second)), Both(second, CharacterClass.ComplementOf(first))),
            _ => Either(first, second),
        };
        return CharacterClass.Of(result);
    }

    /// <summary>Counts a set's ranges against the most there may be.</summary>
    private CharacterSet Count(CharacterSet set)
    {
        combined += set.Ranges.Count;
        if (combined > MostRanges)
        {
            cursor.RefuseUnsupported(cursor.Index, "extended character classes this large");
        }

        return set;
    }

    private static CharacterSet Either(CharacterSet first, CharacterSet second) => CharacterSet.Of([.. first.Ranges, .. second.Ranges]);

    private static CharacterSet Both(CharacterSet first, CharacterSet second) =>
        CharacterClass.ComplementOf(Either(CharacterClass.ComplementOf(first), CharacterClass.ComplementOf(second)));
}
