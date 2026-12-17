namespace Snip.Globset;

/// <summary>
/// A compiled glob: a nondeterministic automaton over UTF-8 bytes. Every way through it advances together,
/// so matching takes time proportional to the program's length times the path's and never backtracks.
/// </summary>
/// <param name="instructions">The steps; the last is the only <see cref="GlobOperation.Match"/>.</param>
internal sealed class GlobProgram(GlobInstruction[] instructions)
{
    private const int LongestProgramOnStack = 128;

    /// <summary>Whether the program matches the whole of <paramref name="path"/>.</summary>
    /// <param name="path">The path as UTF-8.</param>
    public bool IsMatch(ReadOnlySpan<byte> path)
    {
        int length = instructions.Length;
        Span<int> storage = length <= LongestProgramOnStack ? stackalloc int[length * 4] : new int[length * 4];
        Span<int> current = storage[..length];
        Span<int> next = storage.Slice(length, length);
        Span<int> pending = storage.Slice(length * 2, length);
        Span<int> lastVisit = storage.Slice(length * 3, length);

        int visit = 1;
        int currentCount = Follow(0, visit, current, 0, pending, lastVisit);
        foreach (byte value in path)
        {
            visit++;
            int nextCount = Advance(value, visit, current[..currentCount], next, pending, lastVisit);
            if (nextCount == 0)
            {
                return false;
            }

            Span<int> consumed = current;
            current = next;
            next = consumed;
            currentCount = nextCount;
        }

        return lastVisit[length - 1] == visit;
    }

    /// <summary>Consumes <paramref name="value"/> everywhere <paramref name="current"/> can, and fills <paramref name="next"/> with where that leads.</summary>
    /// <returns>The number of entries in <paramref name="next"/>.</returns>
    private int Advance(byte value, int visit, ReadOnlySpan<int> current, Span<int> next, Span<int> pending, Span<int> lastVisit)
    {
        int count = 0;
        foreach (int index in current)
        {
            if (instructions[index].Bytes is { } bytes && bytes.Contains(value))
            {
                count = Follow(index + 1, visit, next, count, pending, lastVisit);
            }
        }

        return count;
    }

    /// <summary>
    /// Adds to <paramref name="reached"/> every instruction that can be reached from <paramref name="start"/>
    /// without consuming a byte and that stops there, skipping those this visit already reached.
    /// </summary>
    /// <returns>The new number of entries in <paramref name="reached"/>.</returns>
    private int Follow(int start, int visit, Span<int> reached, int count, Span<int> pending, Span<int> lastVisit)
    {
        int pendingCount = AddUnvisited(start, visit, pending, 0, lastVisit);
        while (pendingCount > 0)
        {
            int index = pending[--pendingCount];
            GlobInstruction instruction = instructions[index];
            switch (instruction.Operation)
            {
                case GlobOperation.Split:
                    pendingCount = AddUnvisited(instruction.Target, visit, pending, pendingCount, lastVisit);
                    pendingCount = AddUnvisited(index + 1, visit, pending, pendingCount, lastVisit);
                    break;
                case GlobOperation.Jump:
                    pendingCount = AddUnvisited(instruction.Target, visit, pending, pendingCount, lastVisit);
                    break;
                default:
                    reached[count++] = index;
                    break;
            }
        }

        return count;
    }

    private static int AddUnvisited(int index, int visit, Span<int> pending, int count, Span<int> lastVisit)
    {
        if (lastVisit[index] == visit)
        {
            return count;
        }

        lastVisit[index] = visit;
        pending[count] = index;
        return count + 1;
    }
}
