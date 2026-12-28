using System.Globalization;
using System.Text;

namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>
/// Writes a pattern in PCRE2's syntax as a .NET expression that matches the same. Nothing is copied from the pattern: each part is written
/// as what .NET reads the same way, so no part can come to mean something else.
/// </summary>
internal sealed class Pcre2ExpressionWriter
{
    private const string NoHalfPair = "(?![\uDC00-\uDFFF])";
    private const string Never = "(?!)";

    private readonly Pcre2Lengths lengths;
    private readonly int matchStartGroup;
    private readonly TextKinds text;
    private readonly StringBuilder output = new();

    private Pcre2ExpressionWriter(Pcre2Pattern pattern, TextKinds text)
    {
        lengths = pattern.Lengths;
        matchStartGroup = pattern.MatchStartGroup;
        this.text = text;
    }

    /// <summary>Writes a pattern.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="text">What the texts to match can hold.</param>
    /// <returns>An expression to compile without options. Its groups have the numbers PCRE2 gives them.</returns>
    public static string Write(Pcre2Pattern pattern, TextKinds text)
    {
        Pcre2ExpressionWriter writer = new(pattern, text);
        if (text.HasFlag(TextKinds.Supplementary) && pattern.Lengths.Of(pattern.Root).Least == 0)
        {
            // Only a match of no text could lie between the two halves of a character.
            writer.output.Append(NoHalfPair);
        }

        writer.Append(pattern.Root);
        return writer.output.ToString();
    }

    private void Append(Pcre2Node node)
    {
        switch (node)
        {
            case Pcre2Character character:
                output.Append(character.Characters.Write(text));
                break;
            case Pcre2Repetition repetition:
                AppendRepetition(repetition);
                break;
            case Pcre2Group group:
                AppendGroup(group);
                break;
            case Pcre2Conditional conditional:
                AppendConditional(conditional);
                break;
            case Pcre2Sequence sequence:
                sequence.Parts.ToList().ForEach(Append);
                break;
            default:
                output.Append(WriteShort(node));
                break;
        }
    }

    private string WriteShort(Pcre2Node node) => node switch
    {
        Pcre2Position position => Write(position),
        Pcre2LineBreak { IsUnicode: true } => "(?>\\r\\n|[\\n-\\r\\x85\\u2028\\u2029])",
        Pcre2LineBreak => "(?>\\r\\n|[\\n-\\r])",

        // A mark only says something to (*SKIP:name), with which a pattern is not written for .NET.
        Pcre2Verb => string.Empty,
        _ => WriteBackReference((Pcre2BackReference)node),
    };

    private static string WriteBackReference(Pcre2BackReference reference) =>
        string.Create(CultureInfo.InvariantCulture, $"(?{(reference.IgnoresCase ? "i" : string.Empty)}:\\k<{reference.Group.Number}>)");

    private void AppendRepetition(Pcre2Repetition repetition)
    {
        output.Append(repetition.Kind == Pcre2RepetitionKind.Possessive ? "(?>" : string.Empty);
        int copies = lengths.CountCopies(repetition);
        if (copies > 0)
        {
            AppendCopies(repetition, copies);
        }
        else
        {
            AppendRepeated(repetition.Part);
            output.Append(WriteQuantifier(repetition.Least, repetition.Most));
        }

        output.Append(repetition.Kind switch
        {
            Pcre2RepetitionKind.Possessive => ")",
            Pcre2RepetitionKind.Lazy => "?",
            _ => string.Empty,
        });
    }

    /// <summary>
    /// Writes <c>X{1,3}</c> as <c>X{1,1}(?:X(?:X)?)?</c>. .NET leaves a loop when X matched no text; PCRE2, which has copies as here, then still
    /// tries the next X.
    /// </summary>
    private void AppendCopies(Pcre2Repetition repetition, int copies)
    {
        AppendRepeated(repetition.Part);
        output.Append(WriteQuantifier(repetition.Least, repetition.Least));
        for (int copy = 0; copy < copies; copy++)
        {
            output.Append("(?:");
            AppendRepeated(repetition.Part);
        }

        output.Insert(output.Length, ")?", copies);
    }

    /// <summary>
    /// .NET makes one run of <c>(?>a+){2}</c>, which then matches <c>aa</c>. So something that is always true stands after a part that holds back
    /// nothing it took.
    /// </summary>
    private void AppendRepeated(Pcre2Node part)
    {
        if (!HoldsAtomic(part))
        {
            Append(part);
            return;
        }

        output.Append("(?:");
        Append(part);
        output.Append("(?=[\\s\\S]|\\z))");
    }

    private static bool HoldsAtomic(Pcre2Node node) => IsAtomic(node) || Pcre2Lengths.PartsOf(node).Any(HoldsAtomic);

    private static bool IsAtomic(Pcre2Node node) =>
        node is Pcre2Group { Kind: Pcre2GroupKind.Atomic } or Pcre2Repetition { Kind: Pcre2RepetitionKind.Possessive };

    private static string WriteQuantifier(int least, int? most) => (least, most) switch
    {
        (0, null) => "*",
        (1, null) => "+",
        (0, 1) => "?",
        _ => string.Create(CultureInfo.InvariantCulture, $"{{{least},{most}}}"),
    };

    private void AppendGroup(Pcre2Group group)
    {
        if (group.IsLookBehind)
        {
            AppendLookBehind(group);
            return;
        }

        output.Append(group.Kind switch
        {
            Pcre2GroupKind.Atomic => "(?>",
            Pcre2GroupKind.LookAhead => "(?=",
            Pcre2GroupKind.NegativeLookAhead => "(?!",
            _ => group.Number > 0 ? string.Create(CultureInfo.InvariantCulture, $"(?<{group.Number}>") : "(?:",
        });
        AppendBranches(group.Branches, Append);
        output.Append(')');
    }

    private void AppendBranches<T>(IReadOnlyList<T> branches, Action<T> append)
    {
        for (int index = 0; index < branches.Count; index++)
        {
            output.Append(index > 0 ? "|" : string.Empty);
            append(branches[index]);
        }
    }

    private void AppendLookBehind(Pcre2Group group)
    {
        output.Append(group.Kind == Pcre2GroupKind.LookBehind ? "(?<=" : "(?<!");
        AppendBranches([.. group.Branches.SelectMany(branch => Pcre2LookBehindBranch.Split(branch, lengths)!)], AppendLookBehindBranch);
        output.Append(')');
    }

    private void AppendLookBehindBranch(Pcre2LookBehindBranch branch)
    {
        if (branch.Length is not long length)
        {
            Append(branch.Node);
            return;
        }

        output.Append("(?=");
        Append(branch.Node);
        output.Append(')').Append(Pcre2Characters.Any.Write(text)).Append(CultureInfo.InvariantCulture, $"{{{length}}}");
    }

    private void AppendConditional(Pcre2Conditional conditional)
    {
        output.Append("(?(");
        if (conditional.LookAround is Pcre2Node condition)
        {
            output.Append("?=");
            Append(condition);
        }
        else
        {
            // 0 is the group of a condition that is never true.
            int number = conditional.Group?.Number ?? 0;
            output.Append(number > 0 ? number.ToString(CultureInfo.InvariantCulture) : "?=" + Never);
        }

        output.Append(')');
        AppendBranches(conditional.Branches, Append);
        output.Append(')');
    }

    private string Write(Pcre2Position position) => position.Kind switch
    {
        Pcre2PositionKind.Circumflex => WriteCircumflex(position.Flags),
        Pcre2PositionKind.Dollar => WriteDollar(position.Flags),
        Pcre2PositionKind.TextStart => "\\A",
        Pcre2PositionKind.TextEndOrLastLineEnd => WriteDollar(position.Flags with { IsMultiline = false }),
        Pcre2PositionKind.TextEnd => "\\z",
        Pcre2PositionKind.SearchStart => "\\G",

        // A group captured again holds the last place; going back takes the capture away.
        Pcre2PositionKind.MatchStart => string.Create(CultureInfo.InvariantCulture, $"(?<{matchStartGroup}>)"),
        Pcre2PositionKind.WordBoundary => WriteWordBoundary(position.Flags, isBoundary: true),
        Pcre2PositionKind.NoWordBoundary => WriteWordBoundary(position.Flags, isBoundary: false),
        _ => Never,
    };

    /// <summary>The start of a line, which the end of a text after its last line end is not.</summary>
    private static string WriteCircumflex(Pcre2Flags flags) => flags switch
    {
        { IsMultiline: false } => "\\A",
        { EndsLinesWithCarriageReturn: true } => "(?:\\A|(?<=[\\r\\n])(?!(?<=\\r)\\n|\\z))",
        _ => "(?m:^)(?!(?<=\\n)\\z)",
    };

    private static string WriteDollar(Pcre2Flags flags) => flags switch
    {
        { IsMultiline: true, EndsLinesWithCarriageReturn: true } => "(?=[\\r\\n]|\\z)",
        { IsMultiline: true } => "(?m:$)",
        { EndsLinesWithCarriageReturn: true } => "(?=(?:\\r\\n?|\\n)?\\z)",
        _ => "\\Z",
    };

    /// <summary>A boundary between what <c>\w</c> matches and what it does not. .NET's own counts other characters as part of words.</summary>
    private string WriteWordBoundary(Pcre2Flags flags, bool isBoundary)
    {
        string word = Pcre2Characters.Named("word", flags.IsUnicodeClass(Pcre2AsciiClasses.Word))!.Write(text);
        return isBoundary ? $"(?:(?<={word})(?!{word})|(?<!{word})(?={word}))" : $"(?:(?<={word})(?={word})|(?<!{word})(?!{word}))";
    }
}
