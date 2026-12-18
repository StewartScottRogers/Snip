using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>
/// What parsing one verb's flags gave, as mlr 6.24.0's two-pass parse does: the first pass checks
/// every verb's flags (<see cref="Outcome"/>), the second constructs the transformers
/// (<see cref="Construct(VerbConstructionOptions)"/>), which can still fail on a regex that does not compile.
/// </summary>
public sealed class VerbParseResult
{
    private readonly Func<VerbConstructionOptions, IRecordTransformer>? construct;

    private VerbParseResult(VerbParseOutcome outcome, int nextArgumentIndex, string standardOutput, string standardError, Func<VerbConstructionOptions, IRecordTransformer>? construct)
    {
        this.Outcome = outcome;
        this.NextArgumentIndex = nextArgumentIndex;
        this.StandardOutput = standardOutput;
        this.StandardError = standardError;
        this.construct = construct;
    }

    /// <summary>Gets how the parse ended.</summary>
    public VerbParseOutcome Outcome { get; }

    /// <summary>Gets the index of the first argument after the verb's flags (and, for <c>sec2gmt</c>, its field names), when <see cref="Outcome"/> is <see cref="VerbParseOutcome.Parsed"/>.</summary>
    public int NextArgumentIndex { get; }

    /// <summary>Gets what mlr writes to standard output: the verb's usage when help was asked for, otherwise nothing.</summary>
    public string StandardOutput { get; }

    /// <summary>Gets what mlr writes to standard error when the parse failed (each line ending in a newline), otherwise nothing.</summary>
    public string StandardError { get; }

    /// <summary>Makes the transformer the flags describe.</summary>
    /// <param name="options">What the main flags decide for the verb.</param>
    /// <returns>A new transformer.</returns>
    /// <exception cref="InvalidOperationException">The parse did not end in <see cref="VerbParseOutcome.Parsed"/>.</exception>
    /// <exception cref="VerbConstructionException">mlr fails while constructing the verb (a regex that does not compile).</exception>
    public IRecordTransformer Construct(VerbConstructionOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return this.construct is null
            ? throw new InvalidOperationException($"A verb whose parse ended in {this.Outcome} cannot be constructed.")
            : this.construct(options);
    }

    /// <summary>Makes the transformer the flags describe, with the default main flags.</summary>
    /// <returns>A new transformer.</returns>
    public IRecordTransformer Construct() => this.Construct(VerbConstructionOptions.Default);

    internal static VerbParseResult Parsed(int nextArgumentIndex, Func<VerbConstructionOptions, IRecordTransformer> construct) =>
        new(VerbParseOutcome.Parsed, nextArgumentIndex, string.Empty, string.Empty, construct);

    internal static VerbParseResult Help(string usage) => new(VerbParseOutcome.HelpRequested, 0, usage, string.Empty, null);

    internal static VerbParseResult Failed(string message) => new(VerbParseOutcome.Failed, 0, string.Empty, message + "\n", null);
}
