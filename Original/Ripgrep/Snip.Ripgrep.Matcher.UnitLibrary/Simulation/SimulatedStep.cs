namespace Snip.Ripgrep.Matcher.Simulation;

/// <summary>What a step of a program does.</summary>
internal enum SimulatedStepKind
{
    /// <summary>The expression has matched.</summary>
    Match,

    /// <summary>Goes on after a character that matches.</summary>
    Character,

    /// <summary>Goes on at a place that matches.</summary>
    Position,

    /// <summary>Goes on after noting where a group starts or ends.</summary>
    Capture,

    /// <summary>Goes on in two ways, the first preferred. Both can be the same.</summary>
    Fork,
}

/// <summary>A step of the program that an expression becomes.</summary>
/// <param name="Kind">What it does.</param>
/// <param name="Next">The step after it, or the preferred one.</param>
/// <param name="Other">For a fork, the other step; for a capture, twice the group's number, and one more at the group's end.</param>
/// <param name="Characters">For a character, which ones match.</param>
/// <param name="Positions">For a place, which ones match.</param>
internal readonly record struct SimulatedStep(SimulatedStepKind Kind, int Next, int Other = 0, CharacterTest? Characters = null, PositionTest? Positions = null);
