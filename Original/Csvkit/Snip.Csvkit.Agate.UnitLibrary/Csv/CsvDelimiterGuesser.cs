namespace Snip.Csvkit.Agate.Csv;

/// <summary>
/// CPython 3.14's <c>Sniffer._guess_delimiter</c> (<c>Lib/csv.py</c>): in chunks of ten non-empty lines,
/// tallies how often each 7-bit ASCII character occurs on each line, takes the mode of those counts
/// (less the lines that miss it), and picks the character whose mode holds on enough lines.
/// </summary>
internal static class CsvDelimiterGuesser
{
    private const int AsciiCount = 127;
    private const int ChunkSize = 10;

    /// <summary>Guesses the delimiter and whether a space follows it.</summary>
    /// <param name="data">The sample.</param>
    /// <param name="delimiters">The characters the delimiter may be, or <see langword="null"/> for any.</param>
    /// <param name="preferred">The order to prefer when several characters qualify.</param>
    /// <returns>The delimiter (empty when none qualifies) and skipinitialspace.</returns>
    public static (string Delimiter, bool SkipInitialSpace) Guess(string data, IReadOnlyList<char>? delimiters, IReadOnlyList<char> preferred)
    {
        List<string> lines = [.. data.Split('\n').Where(line => line.Length > 0)];
        int chunkLength = Math.Min(ChunkSize, lines.Count);
        List<(int Frequency, int Lines)>[] charFrequency = new List<(int, int)>[AsciiCount];
        (int Frequency, int Lines)?[] modes = new (int, int)?[AsciiCount];
        SortedDictionary<char, (int Frequency, int Lines)> delims = [];
        int iteration = 0;
        for (int start = 0, end = chunkLength; start < lines.Count; start = end, end += chunkLength)
        {
            iteration++;
            Tally(charFrequency, lines, start, Math.Min(end, lines.Count));
            UpdateModes(charFrequency, modes);
            double total = Math.Min(chunkLength * iteration, lines.Count);
            CollectDelimiters(modes, delims, total, delimiters);
            if (delims.Count == 1)
            {
                return WithSkipInitialSpace(delims.Keys.First(), lines[0]);
            }
        }

        return delims.Count == 0 ? (string.Empty, false) : PickAmongSeveral(delims, preferred, lines[0]);
    }

    private static void Tally(List<(int Frequency, int Lines)>[] charFrequency, List<string> lines, int start, int end)
    {
        for (int lineIndex = start; lineIndex < end; lineIndex++)
        {
            int[] counts = new int[AsciiCount];
            foreach (char character in lines[lineIndex].Where(character => character < AsciiCount))
            {
                counts[character]++;
            }

            for (int character = 0; character < AsciiCount; character++)
            {
                charFrequency[character] ??= [];
                AddOne(charFrequency[character], counts[character]);
            }
        }
    }

    private static void AddOne(List<(int Frequency, int Lines)> metaFrequency, int frequency)
    {
        int index = metaFrequency.FindIndex(item => item.Frequency == frequency);
        if (index < 0)
        {
            metaFrequency.Add((frequency, 1));
        }
        else
        {
            metaFrequency[index] = (frequency, metaFrequency[index].Lines + 1);
        }
    }

    private static void UpdateModes(List<(int Frequency, int Lines)>[] charFrequency, (int Frequency, int Lines)?[] modes)
    {
        for (int character = 0; character < AsciiCount; character++)
        {
            List<(int Frequency, int Lines)> items = charFrequency[character];
            if (items.Count > 1 || items[0].Frequency != 0)
            {
                modes[character] = AdjustedMode(items);
            }
        }
    }

    /// <summary>The first most common frequency, with the lines of every other frequency taken from its lines.</summary>
    private static (int Frequency, int Lines) AdjustedMode(List<(int Frequency, int Lines)> items)
    {
        (int Frequency, int Lines) mode = items[0];
        foreach ((int Frequency, int Lines) item in items.Where(item => item.Lines > mode.Lines))
        {
            mode = item;
        }

        int others = items.Sum(item => item.Lines) - mode.Lines;
        return (mode.Frequency, mode.Lines - others);
    }

    private static void CollectDelimiters(
        (int Frequency, int Lines)?[] modes,
        SortedDictionary<char, (int Frequency, int Lines)> delims,
        double total,
        IReadOnlyList<char>? delimiters)
    {
        for (double consistency = 1.0; delims.Count == 0 && consistency >= 0.9; consistency -= 0.01)
        {
            AddConsistentDelimiters(modes, delims, total, consistency, delimiters);
        }
    }

    private static void AddConsistentDelimiters(
        (int Frequency, int Lines)?[] modes,
        SortedDictionary<char, (int Frequency, int Lines)> delims,
        double total,
        double consistency,
        IReadOnlyList<char>? delimiters)
    {
        for (int character = 0; character < AsciiCount; character++)
        {
            if (modes[character] is { } mode && IsConsistent(mode, total, consistency) && IsAllowed((char)character, delimiters))
            {
                delims[(char)character] = mode;
            }
        }
    }

    private static bool IsConsistent((int Frequency, int Lines) mode, double total, double consistency) =>
        mode.Frequency > 0 && mode.Lines > 0 && mode.Lines / total >= consistency;

    private static bool IsAllowed(char character, IReadOnlyList<char>? delimiters) =>
        delimiters is null || delimiters.Contains(character);

    private static (string Delimiter, bool SkipInitialSpace) PickAmongSeveral(
        SortedDictionary<char, (int Frequency, int Lines)> delims, IReadOnlyList<char> preferred, string firstLine)
    {
        foreach (char candidate in preferred.Where(delims.ContainsKey))
        {
            return WithSkipInitialSpace(candidate, firstLine);
        }

        char dominant = delims.MaxBy(pair => (pair.Value.Frequency, pair.Value.Lines, pair.Key)).Key;
        return WithSkipInitialSpace(dominant, firstLine);
    }

    private static (string Delimiter, bool SkipInitialSpace) WithSkipInitialSpace(char delimiter, string firstLine) =>
        (delimiter.ToString(), Count(firstLine, delimiter.ToString()) == Count(firstLine, delimiter + " "));

    private static int Count(string text, string part)
    {
        int count = 0;
        for (int index = text.IndexOf(part, StringComparison.Ordinal); index >= 0; index = text.IndexOf(part, index + part.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }
}
