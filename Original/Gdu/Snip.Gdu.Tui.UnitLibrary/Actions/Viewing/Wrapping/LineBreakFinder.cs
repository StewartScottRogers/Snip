using System.Text;

namespace Snip.Gdu.Tui.Actions.Viewing.Wrapping;

/// <summary>
/// Finds where a line may end, by the rules of Unicode's line breaking (UAX #14, version 15.0) as github.com/rivo/uniseg
/// v0.4.7 applies them for tview. One finder reads one text, character by character.
/// </summary>
internal sealed class LineBreakFinder
{
    private static readonly LineBreakClass[] Any = Enum.GetValues<LineBreakClass>();

    // What may not be parted, not even by spaces (LB7, LB11, LB13 to LB17).
    private static readonly HashSet<(LineBreakClass Before, LineBreakClass After)> UnbrokenBySpaces =
    [
        .. Pairs(Any, [LineBreakClass.Space, LineBreakClass.Mandatory, LineBreakClass.ZeroWidthSpace, LineBreakClass.WordJoiner]),
        .. Pairs(Any, [LineBreakClass.ClosePunctuation, LineBreakClass.CloseParenthesis, LineBreakClass.Exclamation]),
        .. Pairs(Any, [LineBreakClass.InfixSeparator, LineBreakClass.Solidus]),
        .. Pairs([LineBreakClass.OpenPunctuation, LineBreakClass.WideOpenPunctuation], Any),
        .. Pairs([LineBreakClass.Quotation], [LineBreakClass.OpenPunctuation, LineBreakClass.WideOpenPunctuation]),
        .. Pairs([LineBreakClass.ClosePunctuation, LineBreakClass.CloseParenthesis], [LineBreakClass.NonStarter]),
        (LineBreakClass.BreakBoth, LineBreakClass.BreakBoth),
    ];

    // What may not be parted but by spaces (LB11, LB12, LB19 to LB30).
    private static readonly HashSet<(LineBreakClass Before, LineBreakClass After)> Unbroken =
    [
        .. Pairs(Any, [LineBreakClass.Quotation, LineBreakClass.BreakAfter, LineBreakClass.Hyphen, LineBreakClass.NonStarter, LineBreakClass.Inseparable]),
        .. Pairs([LineBreakClass.WordJoiner, LineBreakClass.Glue, LineBreakClass.Quotation, LineBreakClass.BreakBefore], Any),
        .. Pairs([.. Any.Except([LineBreakClass.BreakAfter, LineBreakClass.Hyphen])], [LineBreakClass.Glue]),
        .. Pairs([LineBreakClass.Alphabetic, LineBreakClass.Numeric], [LineBreakClass.Alphabetic, LineBreakClass.Numeric, LineBreakClass.OpenPunctuation]),
        .. Pairs([LineBreakClass.CloseParenthesis, LineBreakClass.Prefix, LineBreakClass.Postfix], [LineBreakClass.Alphabetic, LineBreakClass.Numeric]),
        .. Pairs([LineBreakClass.Alphabetic, LineBreakClass.Ideographic], [LineBreakClass.Postfix]),
        (LineBreakClass.Alphabetic, LineBreakClass.Prefix),
        (LineBreakClass.Prefix, LineBreakClass.Ideographic),
        (LineBreakClass.InfixSeparator, LineBreakClass.Alphabetic),
        (LineBreakClass.Hyphen, LineBreakClass.Numeric),
    ];

    // All that stays with a zero width space (LB7, LB8).
    private static readonly HashSet<LineBreakClass> NeverStartAfterZeroWidthSpace =
        [LineBreakClass.Space, LineBreakClass.ZeroWidthSpace, LineBreakClass.Mandatory];

    // What a number goes on with, but for digits (LB25).
    private static readonly Dictionary<(NumberPart Part, LineBreakClass After), NumberPart> NextNumberPart = new()
    {
        [(NumberPart.Digits, LineBreakClass.InfixSeparator)] = NumberPart.Digits,
        [(NumberPart.Digits, LineBreakClass.Solidus)] = NumberPart.Digits,
        [(NumberPart.Digits, LineBreakClass.ClosePunctuation)] = NumberPart.Closed,
        [(NumberPart.Digits, LineBreakClass.CloseParenthesis)] = NumberPart.Closed,
    };

    private LineBreakClass? before;
    private bool hasSpaces;
    private NumberPart number;

    // How far a number has come (LB25): its digits with their separators, and then a closing bracket.
    private enum NumberPart
    {
        None,
        Digits,
        Closed,
    }

    /// <summary>Reads the next character.</summary>
    /// <param name="rune">The character.</param>
    /// <param name="following">The one after it, or <see langword="null"/> at the end.</param>
    /// <returns>Whether a line may end before it.</returns>
    public LineBreak Next(Rune rune, Rune? following)
    {
        LineBreakClass after = LineBreakClasses.Of(rune);
        if (after == LineBreakClass.CombiningMark)
        {
            if (TakesMark())
            {
                return LineBreak.None;
            }

            after = LineBreakClass.Alphabetic;
        }

        LineBreak found = before switch
        {
            null => LineBreak.None,
            LineBreakClass.Mandatory => LineBreak.Mandatory,
            LineBreakClass known => IsUnbroken(known, after, following) ? LineBreak.None : LineBreak.Allowed,
        };
        Remember(after);
        return found;
    }

    private static IEnumerable<(LineBreakClass Before, LineBreakClass After)> Pairs(LineBreakClass[] before, LineBreakClass[] after) =>
        before.SelectMany(first => after.Select(second => (first, second)));

    // A mark belongs to the character before it, whose class it takes (LB9).
    private bool TakesMark() => !hasSpaces && before is not (null or LineBreakClass.Mandatory or LineBreakClass.ZeroWidthSpace);

    private bool IsUnbroken(LineBreakClass known, LineBreakClass after, Rune? following)
    {
        bool isBeforeDigit = following is Rune next && LineBreakClasses.Of(next) == LineBreakClass.Numeric;

        // uniseg keeps a hyphen before a digit with whatever is before it.
        if (isBeforeDigit && after == LineBreakClass.Hyphen)
        {
            return true;
        }

        return known == LineBreakClass.ZeroWidthSpace
            ? NeverStartAfterZeroWidthSpace.Contains(after)
            : IsUnbrokenText(known, after, isBeforeDigit);
    }

    private bool IsUnbrokenText(LineBreakClass known, LineBreakClass after, bool isBeforeDigit) =>
        UnbrokenBySpaces.Contains((known, after))
        || (!hasSpaces && (Unbroken.Contains((known, after)) || IsInNumber(known, after, isBeforeDigit)));

    private bool IsInNumber(LineBreakClass known, LineBreakClass after, bool isBeforeDigit) => after switch
    {
        LineBreakClass.Numeric => number == NumberPart.Digits,
        LineBreakClass.Prefix or LineBreakClass.Postfix => number != NumberPart.None,
        LineBreakClass.OpenPunctuation => isBeforeDigit && known is LineBreakClass.Prefix or LineBreakClass.Postfix,
        _ => false,
    };

    // Spaces leave what is before them known.
    private void Remember(LineBreakClass after)
    {
        number = after == LineBreakClass.Numeric ? NumberPart.Digits : NextNumberPart.GetValueOrDefault((number, after));
        hasSpaces = after == LineBreakClass.Space;
        if (!hasSpaces || before is null or LineBreakClass.Mandatory)
        {
            before = after;
        }
    }
}
