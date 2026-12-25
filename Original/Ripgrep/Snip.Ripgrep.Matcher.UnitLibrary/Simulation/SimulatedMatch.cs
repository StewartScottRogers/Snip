using System.Globalization;

namespace Snip.Ripgrep.Matcher.Simulation;

/// <summary>A match that <see cref="SimulatedPattern"/> found.</summary>
/// <param name="found">Where it lies.</param>
/// <param name="groupNumbers">The numbers of the named groups.</param>
internal sealed class SimulatedMatch(FoundWay found, IReadOnlyDictionary<string, int> groupNumbers) : CapturedMatch
{
    /// <inheritdoc/>
    public override MatchSpan Span => new(found.Start, found.End - found.Start);

    /// <inheritdoc/>
    public override MatchSpan? FindGroup(string name)
    {
        bool isGroup = int.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out int number) || groupNumbers.TryGetValue(name, out number);
        return isGroup && number > 0 ? CaptureTrail.FindGroup(found.Trail, number) : isGroup ? Span : null;
    }
}
