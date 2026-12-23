namespace Snip.Miller.Verbs.Output;

/// <summary>Makes a verb's transformer. A verb that opens its file, starts its command or makes its folder before the first record does so here.</summary>
/// <param name="outputs">Where the verb writes.</param>
/// <param name="surroundings">What else the verb may reach.</param>
/// <returns>A new transformer.</returns>
/// <exception cref="OutputVerbStoppedException">What the verb writes to cannot be opened.</exception>
public delegate IRecordTransformer OutputVerbConstruction(IVerbOutputs outputs, VerbSurroundings surroundings);

/// <summary>What reading the flags of <c>tee</c> or <c>split</c> gave: how to make the verb, or what stops the run.</summary>
/// <param name="Stop">The help or the wrong flag that stops the run, or <see langword="null"/> when the flags were good.</param>
/// <param name="NextArgumentIndex">When the flags were good, the index just after the verb's last argument.</param>
/// <param name="WriterFlags">The main flags the verb took (<c>--ojson</c>), each with its values, in order.</param>
/// <param name="Construct">When the flags were good, makes the transformer; otherwise <see langword="null"/>.</param>
public sealed record OutputVerbParse(VerbParseResult? Stop, int NextArgumentIndex, IReadOnlyList<string> WriterFlags, OutputVerbConstruction? Construct)
{
    /// <summary>Makes the result of a verb that took its flags.</summary>
    /// <param name="nextArgumentIndex">The index just after the verb's last argument.</param>
    /// <param name="writerFlags">The main flags it took.</param>
    /// <param name="construct">Makes the transformer.</param>
    /// <returns>The result.</returns>
    internal static OutputVerbParse Parsed(int nextArgumentIndex, IReadOnlyList<string> writerFlags, OutputVerbConstruction construct) =>
        new(null, nextArgumentIndex, writerFlags, construct);

    /// <summary>Makes the result of a verb whose flags stop the run.</summary>
    /// <param name="stop">The help or the failure.</param>
    /// <returns>The result.</returns>
    internal static OutputVerbParse Stopped(VerbParseResult stop) => new(stop, 0, [], null);
}
