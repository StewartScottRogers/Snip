using System.Globalization;
using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>
/// The natural order <c>reshape -S -n</c> sorts by, Go's <c>github.com/facette/natsort</c>
/// <c>Compare</c>: the strings are cut into runs of digits and of non-digits, and runs compare as
/// ints when both are digits (and fit a 64-bit int), otherwise as text.
/// </summary>
internal static class NaturalOrder
{
    /// <summary>Tells whether <paramref name="first"/> precedes <paramref name="second"/>, as natsort's <c>Compare</c> does (two strings whose runs all match each precede the other).</summary>
    /// <param name="first">The first string.</param>
    /// <param name="second">The second string.</param>
    /// <returns><see langword="true"/> when <paramref name="first"/> goes first.</returns>
    public static bool Precedes(string first, string second)
    {
        List<string> firstChunks = Chunks(first);
        List<string> secondChunks = Chunks(second);
        for (int index = 0; index < firstChunks.Count; index++)
        {
            if (index >= secondChunks.Count)
            {
                return false;
            }

            int? order = CompareChunks(firstChunks[index], secondChunks[index]);
            if (order is not null)
            {
                return order < 0;
            }

            if (index == firstChunks.Count - 1)
            {
                return true;
            }

            if (index == secondChunks.Count - 1)
            {
                return false;
            }
        }

        return false;
    }

    /// <summary>Compares two runs: as ints when both parse as one, otherwise as text.</summary>
    /// <returns><see langword="null"/> when they are equal, otherwise their order.</returns>
    private static int? CompareChunks(string first, string second)
    {
        bool bothInts = long.TryParse(first, NumberStyles.None, CultureInfo.InvariantCulture, out long firstInt)
            & long.TryParse(second, NumberStyles.None, CultureInfo.InvariantCulture, out long secondInt);
        int order = bothInts ? firstInt.CompareTo(secondInt) : MillerTextEncoding.CompareBytes(first, second);
        return order == 0 ? null : order;
    }

    /// <summary>Cuts text into runs of ASCII digits and runs of anything else, as natsort's <c>(\d+|\D+)</c> does.</summary>
    private static List<string> Chunks(string text)
    {
        List<string> chunks = [];
        int start = 0;
        for (int index = 1; index <= text.Length; index++)
        {
            if (index == text.Length || char.IsAsciiDigit(text[index]) != char.IsAsciiDigit(text[start]))
            {
                chunks.Add(text[start..index]);
                start = index;
            }
        }

        return chunks;
    }
}
