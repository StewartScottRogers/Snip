using System.Globalization;
using System.Text;
using Snip.RustRegex.Structure;

namespace Snip.Ripgrep.Matcher.Supplementary;

/// <summary>
/// Sorts the characters past U+FFFF into kinds, so that every set of a pattern holds all characters of a kind or none, and gives each kind a surrogate
/// to stand for it.
/// </summary>
internal sealed class CharacterKinds
{
    private const int First = char.MaxValue + 1;
    private const char FirstSurrogate = '\uD800';
    private const int Surrogates = 0x800;

    /// <summary>The most steps the sorting may take, for each of which a pattern needs a set or a range.</summary>
    private const int MostSteps = 5_000_000;

    // Where the runs of characters that no set tells apart start, and the kind of each run.
    private readonly int[] starts;
    private readonly int[] kinds;

    private CharacterKinds(int[] starts, int[] kinds)
    {
        this.starts = starts;
        this.kinds = kinds;
    }

    /// <summary>Sorts the characters.</summary>
    /// <param name="sets">The sets, of characters past U+FFFF alone.</param>
    /// <returns>The kinds; null when there are more than surrogates, or finding them would take too long.</returns>
    public static CharacterKinds? Of(IReadOnlyCollection<CharacterSet> sets)
    {
        int[] starts = StartsOf(sets);
        if ((long)starts.Length * sets.Count > MostSteps)
        {
            return null;
        }

        CharacterKinds sorted = new(starts, new int[starts.Length]);
        int next = 0;
        foreach (CharacterSet set in sets)
        {
            next = sorted.Split(set, next);
        }

        return sorted.TryNumberFromZero() ? sorted : null;
    }

    /// <summary>What stands for a character.</summary>
    /// <param name="codePoint">A character past U+FFFF.</param>
    public char StandInFor(int codePoint)
    {
        int run = Array.BinarySearch(starts, codePoint);
        return (char)(FirstSurrogate + kinds[run < 0 ? ~run - 1 : run]);
    }

    /// <summary>Writes what stands for the characters in a set, and for all others, as members of a class.</summary>
    /// <param name="set">One of the sets sorted by.</param>
    public (string Inside, string Outside) Write(CharacterSet set)
    {
        HashSet<int> inside = [.. RunsOf(set).Select(run => kinds[run])];
        return (Write(inside), Write(kinds.Where(kind => !inside.Contains(kind))));
    }

    private static int[] StartsOf(IEnumerable<CharacterSet> sets) =>
    [
        .. sets.SelectMany(set => set.Ranges)
            .SelectMany(range => new[] { range.First, range.Last + 1 })
            .Append(First)
            .Where(start => start <= CharacterSet.LastCodePoint)
            .Distinct()
            .Order(),
    ];

    /// <summary>Splits each kind of which a set holds a part: that part becomes a kind of its own.</summary>
    /// <param name="set">The set.</param>
    /// <param name="last">The last number given to a kind.</param>
    /// <returns>The last number given now.</returns>
    private int Split(CharacterSet set, int last)
    {
        Dictionary<int, int> kindInSet = [];
        foreach (int run in RunsOf(set))
        {
            if (!kindInSet.TryGetValue(kinds[run], out int split))
            {
                split = ++last;
                kindInSet.Add(kinds[run], split);
            }

            kinds[run] = split;
        }

        return last;
    }

    private static string Write(IEnumerable<int> kinds)
    {
        StringBuilder written = new();
        foreach ((int first, int last) in CharacterSet.Of(kinds.Select(kind => (kind, kind))).Ranges)
        {
            written.Append(CultureInfo.InvariantCulture, $"\\u{FirstSurrogate + first:X4}");
            if (last > first)
            {
                written.Append(CultureInfo.InvariantCulture, $"-\\u{FirstSurrogate + last:X4}");
            }
        }

        return written.ToString();
    }

    private IEnumerable<int> RunsOf(CharacterSet set)
    {
        foreach ((int first, int last) in set.Ranges)
        {
            for (int run = Array.BinarySearch(starts, first); run < starts.Length && starts[run] <= last; run++)
            {
                yield return run;
            }
        }
    }

    /// <summary>Numbers the kinds in the order of their first characters, without gaps.</summary>
    /// <returns>Whether there is a surrogate for each.</returns>
    private bool TryNumberFromZero()
    {
        Dictionary<int, int> numbers = [];
        for (int run = 0; run < kinds.Length; run++)
        {
            numbers.TryAdd(kinds[run], numbers.Count);
            kinds[run] = numbers[kinds[run]];
        }

        return numbers.Count <= Surrogates;
    }
}
