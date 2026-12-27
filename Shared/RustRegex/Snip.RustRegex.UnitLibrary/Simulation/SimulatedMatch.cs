using System.Globalization;

namespace Snip.RustRegex.Simulation;

/// <summary>A match that <see cref="SimulatedPattern"/> found.</summary>
public sealed class SimulatedMatch
{
    private readonly FoundWay found;
    private readonly IReadOnlyDictionary<string, int> groupNumbers;

    internal SimulatedMatch(FoundWay found, IReadOnlyDictionary<string, int> groupNumbers)
    {
        this.found = found;
        this.groupNumbers = groupNumbers;
    }

    /// <summary>Where the match starts in the text.</summary>
    public int Index => found.Start;

    /// <summary>How long it is.</summary>
    public int Length => found.End - found.Start;

    /// <summary>Where a group last matched; null when there is no such group or it took no part in the match.</summary>
    /// <param name="name">The group's name, or its number, counted in the order the groups open; 0 is the whole match.</param>
    public (int Index, int Length)? FindGroup(string name)
    {
        bool isGroup = int.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out int number) || groupNumbers.TryGetValue(name, out number);
        return isGroup && number > 0 ? CaptureTrail.FindGroup(found.Trail, number) : isGroup ? (Index, Length) : null;
    }
}
