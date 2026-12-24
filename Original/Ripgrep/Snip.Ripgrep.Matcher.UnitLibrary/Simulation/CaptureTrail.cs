namespace Snip.Ripgrep.Matcher.Simulation;

/// <summary>Where one way to match met the start or end of a group, the last first. Ways that were one until some place share what is before it.</summary>
/// <param name="edge">Twice the group's number, and one more at its end.</param>
/// <param name="position">Where it was.</param>
/// <param name="previous">What was met before; null for the first.</param>
internal sealed class CaptureTrail(int edge, int position, CaptureTrail? previous)
{
    private readonly int edge = edge;
    private readonly int position = position;
    private readonly CaptureTrail? previous = previous;

    /// <summary>What a group last matched; null when it took no part.</summary>
    /// <param name="trail">What was met; null for nothing.</param>
    /// <param name="number">The group's number, which no group need have.</param>
    public static MatchSpan? FindGroup(CaptureTrail? trail, int number) =>
        FindLast(trail, (2L * number) + 1) is int end && FindLast(trail, 2L * number) is int start ? new MatchSpan(start, end - start) : null;

    private static int? FindLast(CaptureTrail? trail, long edge)
    {
        while (trail is not null && trail.edge != edge)
        {
            trail = trail.previous;
        }

        return trail?.position;
    }
}
