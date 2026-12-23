using System.Globalization;
using System.Text;
using Snip.TerminalDevices;

namespace Snip.Gdu.Tui.Actions.Viewing.Wrapping;

/// <summary>
/// The line breaking class of a character: exact for ASCII and Latin-1 and for the punctuation listed here, and for
/// the rest what its general category and its width suggest (ADR-0313). The base class library has no such table.
/// </summary>
internal static class LineBreakClasses
{
    private static readonly Dictionary<int, LineBreakClass> Listed = List(
        (LineBreakClass.Mandatory, "\n\v\f\r\u0085\u2028\u2029"),
        (LineBreakClass.Space, " "),
        (LineBreakClass.BreakAfter, "\t|\u00AD\u2010\u2012\u2013\u3000"),
        (LineBreakClass.BreakBefore, "\u00B4"),
        (LineBreakClass.BreakBoth, "\u2014"),
        (LineBreakClass.Hyphen, "-"),
        (LineBreakClass.ClosePunctuation, "}\u3001\u3002\uFE11\uFE12\uFE50\uFE52\uFF0C\uFF0E\uFF61\uFF64"),
        (LineBreakClass.CloseParenthesis, ")]"),
        (LineBreakClass.Exclamation, "!?\uFE15\uFE16\uFE56\uFE57\uFF01\uFF1F"),
        (LineBreakClass.InfixSeparator, ",.:;"),
        (LineBreakClass.Solidus, "/"),
        (LineBreakClass.OpenPunctuation, "([{\u00A1\u00BF"),
        (LineBreakClass.Quotation, "\"'\u00AB\u00BB"),
        (LineBreakClass.Prefix, "$+\\\u00A3\u00A4\u00A5\u00B1\u2116\u2212\u2213"),
        (LineBreakClass.Postfix, "%\u00A2\u00B0\u2030\u2031\u2032\u2033\u2034\u2103\u2109"),
        (LineBreakClass.NonStarter, "\u203C\u203D\u2047\u2048\u2049\u3005\u301C\u303B\u309B\u309C\u309D\u309E\u30A0\u30FB\u30FD\u30FE\uFF1A\uFF1B"
            + "ぁぃぅぇぉっゃゅょゎゕゖァィゥェォッャュョヮヵヶー"),
        (LineBreakClass.Inseparable, "\u2024\u2025\u2026"),
        (LineBreakClass.Glue, "\u00A0\u2007\u2011\u202F"),
        (LineBreakClass.WordJoiner, "\u2060\uFEFF"),
        (LineBreakClass.ZeroWidthSpace, "\u200B"));

    private static readonly Dictionary<UnicodeCategory, LineBreakClass> OfCategory = new()
    {
        [UnicodeCategory.DecimalDigitNumber] = LineBreakClass.Numeric,
        [UnicodeCategory.CurrencySymbol] = LineBreakClass.Prefix,
        [UnicodeCategory.OpenPunctuation] = LineBreakClass.OpenPunctuation,
        [UnicodeCategory.ClosePunctuation] = LineBreakClass.ClosePunctuation,
        [UnicodeCategory.InitialQuotePunctuation] = LineBreakClass.Quotation,
        [UnicodeCategory.FinalQuotePunctuation] = LineBreakClass.Quotation,
        [UnicodeCategory.DashPunctuation] = LineBreakClass.BreakAfter,
        [UnicodeCategory.SpaceSeparator] = LineBreakClass.BreakAfter,
        [UnicodeCategory.NonSpacingMark] = LineBreakClass.CombiningMark,
        [UnicodeCategory.SpacingCombiningMark] = LineBreakClass.CombiningMark,
        [UnicodeCategory.EnclosingMark] = LineBreakClass.CombiningMark,
        [UnicodeCategory.Control] = LineBreakClass.CombiningMark,
        [UnicodeCategory.Format] = LineBreakClass.CombiningMark,
    };

    private static readonly Dictionary<LineBreakClass, LineBreakClass> WhenWide = new()
    {
        [LineBreakClass.Alphabetic] = LineBreakClass.Ideographic,
        [LineBreakClass.OpenPunctuation] = LineBreakClass.WideOpenPunctuation,
    };

    /// <summary>The class of a character.</summary>
    /// <param name="rune">The character.</param>
    public static LineBreakClass Of(Rune rune)
    {
        if (Listed.TryGetValue(rune.Value, out LineBreakClass listed))
        {
            return listed;
        }

        LineBreakClass suggested = OfCategory.GetValueOrDefault(Rune.GetUnicodeCategory(rune), LineBreakClass.Alphabetic);
        return TerminalCellWidth.Of(rune) == 2 ? WhenWide.GetValueOrDefault(suggested, suggested) : suggested;
    }

    private static Dictionary<int, LineBreakClass> List(params (LineBreakClass Class, string Characters)[] classes) =>
        classes.SelectMany(entry => entry.Characters.Select(character => (Character: (int)character, entry.Class)))
            .ToDictionary(entry => entry.Character, entry => entry.Class);
}
