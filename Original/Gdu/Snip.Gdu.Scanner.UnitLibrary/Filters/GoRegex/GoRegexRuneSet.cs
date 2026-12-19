using System.Globalization;
using System.Text;

namespace Snip.Gdu.Scanner.Filters.GoRegex;

/// <summary>A set of Unicode code points kept as sorted, merged ranges, as Go's <c>regexp/syntax</c> keeps a character class, written out as a .NET pattern that matches one whole code point.</summary>
internal sealed class GoRegexRuneSet
{
    /// <summary>The highest Unicode code point.</summary>
    public const int MaxRune = 0x10FFFF;

    private const int FirstSurrogate = 0xD800;
    private const int LastSurrogate = 0xDFFF;
    private const int FirstAstral = 0x10000;

    private readonly List<(int Lo, int Hi)> _ranges;

    private GoRegexRuneSet(List<(int Lo, int Hi)> ranges) => _ranges = ranges;

    /// <summary>Gets the ranges, sorted and merged.</summary>
    public IReadOnlyList<(int Lo, int Hi)> Ranges => _ranges;

    /// <summary>Makes a set from ranges in any order, overlapping or not.</summary>
    /// <param name="ranges">The inclusive ranges.</param>
    /// <returns>The set.</returns>
    public static GoRegexRuneSet Of(IEnumerable<(int Lo, int Hi)> ranges)
    {
        List<(int Lo, int Hi)> merged = [];
        foreach ((int lo, int hi) in ranges.OrderBy(range => range.Lo))
        {
            if (merged.Count > 0 && lo <= merged[^1].Hi + 1)
            {
                merged[^1] = (merged[^1].Lo, Math.Max(merged[^1].Hi, hi));
            }
            else
            {
                merged.Add((lo, hi));
            }
        }

        return new(merged);
    }

    /// <summary>Makes a set of one code point.</summary>
    /// <param name="rune">The code point.</param>
    /// <returns>The set.</returns>
    public static GoRegexRuneSet Single(int rune) => new([(rune, rune)]);

    /// <summary>Adds the other set's code points.</summary>
    /// <param name="other">The other set.</param>
    /// <returns>The union.</returns>
    public GoRegexRuneSet Union(GoRegexRuneSet other) => Of(_ranges.Concat(other._ranges));

    /// <summary>Gives every code point this set leaves out.</summary>
    /// <returns>The complement within 0 to <see cref="MaxRune"/>.</returns>
    public GoRegexRuneSet Negate()
    {
        List<(int Lo, int Hi)> complement = [];
        int next = 0;
        foreach ((int lo, int hi) in _ranges)
        {
            if (lo > next)
            {
                complement.Add((next, lo - 1));
            }

            next = hi + 1;
        }

        if (next <= MaxRune)
        {
            complement.Add((next, MaxRune));
        }

        return new(complement);
    }

    /// <summary>Adds every code point that is a simple case fold of one in the set, as Go does under <c>(?i)</c>.</summary>
    /// <returns>The folded set.</returns>
    public GoRegexRuneSet Fold()
    {
        List<(int Lo, int Hi)> folded = [.. _ranges];
        foreach (KeyValuePair<int, int[]> orbit in GoRegexCaseOrbits.ByRune)
        {
            if (Contains(orbit.Key))
            {
                folded.AddRange(orbit.Value.Select(rune => (rune, rune)));
            }
        }

        return Of(folded);
    }

    /// <summary>Tells whether the set holds a code point.</summary>
    /// <param name="rune">The code point.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public bool Contains(int rune) => _ranges.Exists(range => range.Lo <= rune && rune <= range.Hi);

    /// <summary>Writes the set as a .NET pattern matching one code point of it: one UTF-16 unit, or a surrogate pair for a code point above U+FFFF.</summary>
    /// <returns>The pattern.</returns>
    public string ToDotNet()
    {
        if (_ranges.Count == 1 && _ranges[0].Lo == _ranges[0].Hi)
        {
            return EscapeRune(_ranges[0].Lo);
        }

        List<string> alternatives = [.. AstralAlternatives()];
        string basic = BasicClass();
        if (basic.Length > 0)
        {
            alternatives.Add(basic);
        }

        return alternatives.Count switch
        {
            0 => "(?!)",
            1 => alternatives[0],
            _ => $"(?:{string.Join('|', alternatives)})",
        };
    }

    /// <summary>Escapes one code point for a .NET pattern.</summary>
    /// <param name="rune">The code point.</param>
    /// <returns><c>\uXXXX</c>, or two of them for a code point above U+FFFF.</returns>
    public static string EscapeRune(int rune) =>
        rune < FirstAstral ? Unit(rune) : string.Concat(char.ConvertFromUtf32(rune).Select(unit => Unit(unit)));

    private static string Unit(int unit) => "\\u" + unit.ToString("X4", CultureInfo.InvariantCulture);

    private string BasicClass()
    {
        StringBuilder items = new();
        foreach ((int lo, int hi) in _ranges)
        {
            AppendBasic(items, lo, Math.Min(hi, FirstSurrogate - 1));
            AppendBasic(items, Math.Max(lo, LastSurrogate + 1), Math.Min(hi, FirstAstral - 1));
        }

        return items.Length == 0 ? string.Empty : $"[{items}]";
    }

    private static void AppendBasic(StringBuilder items, int lo, int hi)
    {
        if (lo <= hi)
        {
            items.Append(lo == hi ? Unit(lo) : $"{Unit(lo)}-{Unit(hi)}");
        }
    }

    private IEnumerable<string> AstralAlternatives()
    {
        foreach ((int lo, int hi) in _ranges.Where(range => range.Hi >= FirstAstral))
        {
            foreach (string alternative in SurrogateRanges(Math.Max(lo, FirstAstral), hi))
            {
                yield return alternative;
            }
        }
    }

    private static IEnumerable<string> SurrogateRanges(int lo, int hi)
    {
        (int loHigh, int loLow) = Surrogates(lo);
        (int hiHigh, int hiLow) = Surrogates(hi);
        if (loHigh == hiHigh)
        {
            yield return Unit(loHigh) + LowClass(loLow, hiLow);
            yield break;
        }

        yield return Unit(loHigh) + LowClass(loLow, 0xDFFF);
        if (hiHigh - loHigh > 1)
        {
            yield return $"[{Unit(loHigh + 1)}-{Unit(hiHigh - 1)}]{LowClass(0xDC00, 0xDFFF)}";
        }

        yield return Unit(hiHigh) + LowClass(0xDC00, hiLow);
    }

    private static (int High, int Low) Surrogates(int rune) =>
        (0xD800 + ((rune - FirstAstral) >> 10), 0xDC00 + ((rune - FirstAstral) & 0x3FF));

    private static string LowClass(int lo, int hi) => lo == hi ? Unit(lo) : $"[{Unit(lo)}-{Unit(hi)}]";
}
