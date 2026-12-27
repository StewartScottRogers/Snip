namespace Snip.RustRegex.Simulation;

/// <summary>A part of an expression to simulate.</summary>
/// <param name="IsZeroWidth">Whether it only ever matches no text.</param>
/// <param name="MayBeEmpty">Whether it can match no text.</param>
internal abstract record SimulatedNode(bool IsZeroWidth, bool MayBeEmpty);

/// <summary>One character.</summary>
/// <param name="Test">Which characters match.</param>
internal sealed record CharacterNode(CharacterTest Test) : SimulatedNode(IsZeroWidth: false, MayBeEmpty: false);

/// <summary>A place in the text, such as the start of a line.</summary>
/// <param name="Test">Which places match.</param>
internal sealed record PositionNode(PositionTest Test) : SimulatedNode(IsZeroWidth: true, MayBeEmpty: true);

/// <summary>Parts one after the other.</summary>
/// <param name="Parts">The parts; none matches no text.</param>
internal sealed record SequenceNode(IReadOnlyList<SimulatedNode> Parts)
    : SimulatedNode(Parts.All(part => part.IsZeroWidth), Parts.All(part => part.MayBeEmpty));

/// <summary>One of some parts, the first preferred.</summary>
/// <param name="Parts">The parts; one at least.</param>
internal sealed record ChoiceNode(IReadOnlyList<SimulatedNode> Parts)
    : SimulatedNode(Parts.All(part => part.IsZeroWidth), Parts.Any(part => part.MayBeEmpty));

/// <summary>A capture group.</summary>
/// <param name="Number">Its number.</param>
/// <param name="Captured">What it captures.</param>
internal sealed record CaptureNode(int Number, SimulatedNode Captured) : SimulatedNode(Captured.IsZeroWidth, Captured.MayBeEmpty);

/// <summary>A part a number of times.</summary>
/// <param name="Repeated">The part.</param>
/// <param name="Least">The fewest times.</param>
/// <param name="Most">The most times; null when there is no end.</param>
/// <param name="IsLazy">Whether fewer times are preferred.</param>
internal sealed record RepetitionNode(SimulatedNode Repeated, int Least, int? Most, bool IsLazy)
    : SimulatedNode(Repeated.IsZeroWidth || Most == 0, Least == 0 || Repeated.MayBeEmpty);
