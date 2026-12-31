namespace Snip.Diff.Comparison;

/// <summary>Gives equal lines of two files the same number, so that the comparison compares numbers.</summary>
internal static class LineNumbering
{
    /// <summary>Numbers the lines of both files.</summary>
    /// <param name="old">The first file's lines.</param>
    /// <param name="new">The second file's lines.</param>
    /// <param name="key">What of a line is compared.</param>
    /// <returns>A number for each line of each file, from 0, and how many different lines there are.</returns>
    public static (int[] Old, int[] New, int Distinct) Number(LineSet old, LineSet @new, LineKey key)
    {
        Dictionary<ReadOnlyMemory<byte>, int> numbers = new(ByteContentComparer.Instance);
        int[] oldNumbers = NumberLines(old, key, numbers);
        int[] newNumbers = NumberLines(@new, key, numbers);
        return (oldNumbers, newNumbers, numbers.Count);
    }

    private static int[] NumberLines(LineSet lines, LineKey key, Dictionary<ReadOnlyMemory<byte>, int> numbers)
    {
        int[] result = new int[lines.Count];
        for (int index = 0; index < result.Length; index++)
        {
            ReadOnlyMemory<byte> line = key.Of(lines[index]);
            if (!numbers.TryGetValue(line, out int number))
            {
                number = numbers.Count;
                numbers.Add(line, number);
            }

            result[index] = number;
        }

        return result;
    }

    private sealed class ByteContentComparer : IEqualityComparer<ReadOnlyMemory<byte>>
    {
        public static readonly ByteContentComparer Instance = new();

        public bool Equals(ReadOnlyMemory<byte> x, ReadOnlyMemory<byte> y) => x.Span.SequenceEqual(y.Span);

        public int GetHashCode(ReadOnlyMemory<byte> obj)
        {
            HashCode hash = default;
            hash.AddBytes(obj.Span);
            return hash.ToHashCode();
        }
    }
}
