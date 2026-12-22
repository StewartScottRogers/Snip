namespace Snip.Csvkit.Arguments.Common.WindowsArgumentExpansion;

/// <summary>
/// CPython 3.14.11's <c>fnmatch.filter</c> on Windows (<c>Lib/fnmatch.py</c> lines 53-209): one file name
/// pattern, matched without regard to case. Python compiles the pattern to a regular expression; this
/// matches it directly, by code point, so no pattern raises <c>re.error</c>, nor does any in 3.14.11.
/// </summary>
internal sealed class FileNamePattern
{
    // One entry per pattern element: the test for one character, or null for a run of asterisks.
    private readonly List<Func<int, bool>?> elements = [];

    /// <summary>Initializes a new instance of the <see cref="FileNamePattern"/> class.</summary>
    /// <param name="pattern">The pattern: <c>*</c>, <c>?</c>, <c>[seq]</c>, <c>[!seq]</c> and literal text.</param>
    public FileNamePattern(string pattern)
    {
        int[] characters = NormalizeCase(pattern);
        int index = 0;
        while (index < characters.Length)
        {
            index = AddElement(characters, index);
        }
    }

    /// <summary>Whether the whole of <paramref name="name"/> matches.</summary>
    /// <param name="name">The file name.</param>
    /// <returns>Whether it matches.</returns>
    public bool IsMatch(string name)
    {
        int[] characters = NormalizeCase(name);

        // The positions in the name, ascending, that the elements so far can end at.
        List<int> ends = [0];
        foreach (Func<int, bool>? element in elements)
        {
            ends = element is null
                ? [.. ends.Take(1).SelectMany(first => Enumerable.Range(first, characters.Length - first + 1))]
                : [.. ends.Where(end => end < characters.Length && element(characters[end])).Select(end => end + 1)];
        }

        return ends.Contains(characters.Length);
    }

    // ntpath.normcase, then code points, since Python's ? matches one of those and not a UTF-16 unit.
    private static int[] NormalizeCase(string text)
    {
        string lower = text.ToLowerInvariant();
        List<int> characters = [];
        for (int index = 0; index < lower.Length; index++)
        {
            bool isPair = index + 1 < lower.Length && char.IsSurrogatePair(lower[index], lower[index + 1]);
            characters.Add(isPair ? char.ConvertToUtf32(lower[index], lower[++index]) : lower[index]);
        }

        return [.. characters];
    }

    private int AddElement(int[] pattern, int index)
    {
        int character = pattern[index];
        switch (character)
        {
            case '*':
                elements.Add(null);
                return index + 1;
            case '?':
                elements.Add(_ => true);
                return index + 1;
            case '[' when FindSetEnd(pattern, index + 1) is int end and >= 0:
                elements.Add(FileNameCharacterSet.Parse(pattern[(index + 1)..end]));
                return end + 1;
            default:
                elements.Add(candidate => candidate == character);
                return index + 1;
        }
    }

    // The closing bracket; one that comes first, or first after !, is a member of the set. -1 when there is none.
    private static int FindSetEnd(int[] pattern, int start)
    {
        int first = start < pattern.Length && pattern[start] == '!' ? start + 1 : start;
        return first + 1 < pattern.Length ? Array.IndexOf(pattern, ']', first + 1) : -1;
    }
}
