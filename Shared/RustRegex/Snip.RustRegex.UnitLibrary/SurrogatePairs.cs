using System.Globalization;
using System.Text;
using Snip.RustRegex.Structure;

namespace Snip.RustRegex;

/// <summary>
/// Writes characters past U+FFFF for .NET, which reads each as a high and a low surrogate, two characters of their own.
/// </summary>
internal static class SurrogatePairs
{
    /// <summary>All surrogates, as members of a class.</summary>
    public const string All = "\\uD800-\\uDFFF";

    private const int FirstSupplementary = char.MaxValue + 1;
    private const int PerHighSurrogate = 0x400;

    /// <summary>The ranges a range of characters comes to when its surrogates and those past U+FFFF are left out.</summary>
    /// <param name="first">The first character, which is no surrogate.</param>
    /// <param name="last">The last, which is none either.</param>
    public static IEnumerable<(int First, int Last)> WithoutThem(int first, int last)
    {
        (int First, int Last)[] parts = [(first, Math.Min(last, 0xD7FF)), (Math.Max(first, 0xE000), Math.Min(last, char.MaxValue))];
        return parts.Where(part => part.First <= part.Last);
    }

    /// <summary>Writes an expression for the characters of a set past U+FFFF, as choices of one pair each; empty when there are none.</summary>
    /// <param name="set">The set.</param>
    public static string Write(CharacterSet set)
    {
        SortedDictionary<int, StringBuilder> lowOfHigh = [];
        foreach ((int first, int last) in set.Ranges.Where(range => range.Last >= FirstSupplementary))
        {
            Add(Math.Max(first, FirstSupplementary) - FirstSupplementary, last - FirstSupplementary, lowOfHigh);
        }

        // High surrogates with the same low ones after them share a choice, so that a whole plane takes no more room than one character.
        return string.Join('|', lowOfHigh
            .GroupBy(pair => pair.Value.ToString(), pair => pair.Key)
            .Select(same => $"[{string.Concat(CharacterSet.Of(same.Select(high => (high, high))).Ranges.Select(range => Range(range.First, range.Last)))}][{same.Key}]"));
    }

    private static void Add(int first, int last, SortedDictionary<int, StringBuilder> lowOfHigh)
    {
        for (int start = first; start <= last; start = ((start / PerHighSurrogate) + 1) * PerHighSurrogate)
        {
            int high = 0xD800 + (start / PerHighSurrogate);
            int end = Math.Min(last, start | (PerHighSurrogate - 1));
            if (!lowOfHigh.TryGetValue(high, out StringBuilder? low))
            {
                lowOfHigh.Add(high, low = new StringBuilder());
            }

            low.Append(Range(0xDC00 + (start % PerHighSurrogate), 0xDC00 + (end % PerHighSurrogate)));
        }
    }

    private static string Range(int first, int last) =>
        string.Create(CultureInfo.InvariantCulture, $"\\u{first:X4}") + (last > first ? string.Create(CultureInfo.InvariantCulture, $"-\\u{last:X4}") : string.Empty);
}
