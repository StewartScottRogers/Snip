using Snip.RustRegex.Simulation;

namespace Snip.Ripgrep.Matcher;

/// <summary>A match of <see cref="SimulatedPattern"/>.</summary>
/// <param name="match">The match.</param>
internal sealed class SimulatedCapturedMatch(SimulatedMatch match) : CapturedMatch
{
    /// <inheritdoc/>
    public override MatchSpan Span => new(match.Index, match.Length);

    /// <inheritdoc/>
    public override MatchSpan? FindGroup(string name) => match.FindGroup(name) is (int index, int length) ? new MatchSpan(index, length) : null;
}
