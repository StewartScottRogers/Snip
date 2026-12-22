namespace Snip.Csvkit.Arguments.Common.WindowsArgumentExpansion;

/// <summary>The inside of a <c>[...]</c> in a file name pattern, read as CPython 3.14.11's <c>fnmatch._translate</c> does (<c>Lib/fnmatch.py</c> lines 138-179).</summary>
internal static class FileNameCharacterSet
{
    /// <summary>Returns the test for one character that the set stands for.</summary>
    /// <param name="content">The code points between the brackets.</param>
    /// <returns>Whether a code point is in the set, or not in it for <c>[!...]</c>.</returns>
    public static Func<int, bool> Parse(int[] content)
    {
        List<List<int>> chunks = SplitAtRangeHyphens(content);
        RemoveEmptyRanges(chunks);

        bool isNegated = chunks[0].FirstOrDefault() == '!';
        if (isNegated)
        {
            chunks[0].RemoveAt(0);
        }

        (int First, int Last)[] ranges =
        [
            .. chunks.SelectMany(chunk => chunk).Select(member => (member, member)),
            .. chunks.Zip(chunks.Skip(1), RangeBetween),
        ];
        return character => isNegated != ranges.Any(range => character >= range.First && character <= range.Last);
    }

    // When removing an empty range left nothing before the hyphen, it stands for itself.
    private static (int First, int Last) RangeBetween(List<int> chunk, List<int> next) =>
        chunk.Count > 0 ? (chunk[^1], next[0]) : ('-', '-');

    // Splits at each hyphen that makes a range: not one that comes first (or first after !), last, or straight
    // after a range's end. Each chunk's last character and the next chunk's first are a range's two ends.
    private static List<List<int>> SplitAtRangeHyphens(int[] content)
    {
        List<List<int>> chunks = [];
        int start = 0;
        int searchFrom = content[0] == '!' ? 2 : 1;
        while (searchFrom < content.Length - 1 && Array.IndexOf(content, '-', searchFrom, content.Length - 1 - searchFrom) is int hyphen and >= 0)
        {
            chunks.Add([.. content[start..hyphen]]);
            start = hyphen + 1;
            searchFrom = hyphen + 3;
        }

        chunks.Add([.. content[start..]]);
        return chunks;
    }

    // [z-a] matches nothing, so both its ends go and the chunks around them join.
    private static void RemoveEmptyRanges(List<List<int>> chunks)
    {
        for (int index = chunks.Count - 1; index > 0; index--)
        {
            if (chunks[index - 1][^1] > chunks[index][0])
            {
                chunks[index - 1] = [.. chunks[index - 1][..^1], .. chunks[index][1..]];
                chunks.RemoveAt(index);
            }
        }
    }
}
