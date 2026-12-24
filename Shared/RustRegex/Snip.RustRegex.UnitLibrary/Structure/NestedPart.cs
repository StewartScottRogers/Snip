namespace Snip.RustRegex.Structure;

/// <summary>A part of a pattern that holds other parts, as the regex crate counts them against its limit on nesting: groups, repetitions, classes, and two or more things in a row or to choose from.</summary>
internal sealed class NestedPart
{
    private readonly int start;
    private readonly int end;

    // Each is deeper than those before it; the others are never asked for.
    private readonly NestedPart[] deepest = [];

    /// <summary>Creates a part.</summary>
    /// <param name="start">Where it starts in the pattern.</param>
    /// <param name="end">Where it ends.</param>
    /// <param name="inner">The parts it holds, in order; null for one that holds no others.</param>
    public NestedPart(int start, int end, IEnumerable<NestedPart?> inner)
    {
        this.start = start;
        this.end = end;
        foreach (NestedPart? part in inner)
        {
            if (part is not null && part.Depth >= Depth)
            {
                deepest = [.. deepest, part];
                Depth = part.Depth + 1;
            }
        }
    }

    /// <summary>How many parts lie in one another, itself included.</summary>
    public int Depth { get; } = 1;

    /// <summary>The first part that lies in <paramref name="limit"/> others; null when there is none.</summary>
    /// <param name="limit">The most parts that may lie in one another.</param>
    public Range? FindPast(int limit)
    {
        if (Depth <= limit)
        {
            return null;
        }

        NestedPart part = this;
        for (int left = limit; left > 0; left--)
        {
            part = Array.Find(part.deepest, inner => inner.Depth >= left)!;
        }

        return part.start..part.end;
    }
}
