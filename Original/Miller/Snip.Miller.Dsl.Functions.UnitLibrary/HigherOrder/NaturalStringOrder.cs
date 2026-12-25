using System.Globalization;

namespace Snip.Miller.Dsl.Functions.HigherOrderFunctions;

/// <summary>
/// The natural order of <c>github.com/facette/natsort</c> (BSD-3-Clause, at 2cd4dd1e2dcb), which Miller's
/// <c>sort</c> uses for its <c>t</c> flag: each string splits into runs of ASCII digits and of other
/// characters, digit runs compare as integers and other runs by their characters. Like the original,
/// two strings with equal runs each "precede" the other.
/// </summary>
internal static class NaturalStringOrder
{
    /// <summary>Returns natsort's <c>Compare(a, b)</c>: whether <paramref name="left"/> precedes <paramref name="right"/>.</summary>
    /// <param name="left">The first string.</param>
    /// <param name="right">The second string.</param>
    /// <returns>Whether the first precedes the second.</returns>
    public static bool Precedes(string left, string right)
    {
        List<string> leftChunks = Chunk(left);
        List<string> rightChunks = Chunk(right);
        for (int index = 0; index < leftChunks.Count; index++)
        {
            if (index >= rightChunks.Count)
            {
                return false;
            }

            int order = CompareChunks(leftChunks[index], rightChunks[index]);
            if (order != 0)
            {
                return order < 0;
            }

            if (index == leftChunks.Count - 1)
            {
                return true;
            }

            if (index == rightChunks.Count - 1)
            {
                return false;
            }
        }

        return false;
    }

    private static int CompareChunks(string left, string right)
    {
        bool leftIsInteger = long.TryParse(left, NumberStyles.None, CultureInfo.InvariantCulture, out long leftNumber);
        bool rightIsInteger = long.TryParse(right, NumberStyles.None, CultureInfo.InvariantCulture, out long rightNumber);
        return leftIsInteger && rightIsInteger
            ? leftNumber.CompareTo(rightNumber)
            : MillerTextEncoding.CompareBytes(left, right);
    }

    private static List<string> Chunk(string text)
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
