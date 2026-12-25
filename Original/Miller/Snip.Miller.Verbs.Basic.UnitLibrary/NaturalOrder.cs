using System.Globalization;
using System.Text.RegularExpressions;
using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

/// <summary>
/// The natural order Miller's <c>sort -t</c> uses: a translation of <c>Compare</c> from
/// github.com/facette/natsort (BSD-3-Clause, Copyright (c) 2015 Vincent Batoufflet and Marc
/// Falzon), which splits strings into runs of digits and non-digits and compares digit runs as
/// ints.
/// </summary>
internal static class NaturalOrder
{
    private static readonly Regex ChunkPattern = new("[0-9]+|[^0-9]+", RegexOptions.CultureInvariant);

    /// <summary>Tells whether <paramref name="left"/> precedes <paramref name="right"/> in natural order, exactly as natsort's <c>Compare</c> answers.</summary>
    public static bool Precedes(string left, string right)
    {
        string[] leftChunks = Chunks(left);
        string[] rightChunks = Chunks(right);
        for (int i = 0; i < leftChunks.Length; i++)
        {
            if (i >= rightChunks.Length)
            {
                return false;
            }

            int order = CompareChunks(leftChunks[i], rightChunks[i]);
            if (order != 0)
            {
                return order < 0;
            }

            if (i == leftChunks.Length - 1)
            {
                return true;
            }

            if (i == rightChunks.Length - 1)
            {
                return false;
            }
        }

        return false;
    }

    private static int CompareChunks(string left, string right)
    {
        bool bothInts = TryAtoi(left, out long leftInt) & TryAtoi(right, out long rightInt);
        return bothInts ? leftInt.CompareTo(rightInt) : MillerTextEncoding.CompareBytes(left, right);
    }

    private static bool TryAtoi(string chunk, out long value) =>
        long.TryParse(chunk, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);

    private static string[] Chunks(string text) => [.. ChunkPattern.Matches(text).Select(match => match.Value)];
}
