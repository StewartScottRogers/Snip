namespace Snip.Miller.Verbs.Contracts;

/// <summary>
/// What reading one verb's flags gave. mlr 6.24.0 reads the command line twice: the first pass checks every verb's
/// flags (<see cref="Outcome"/>), the second constructs the transformers (<see cref="Construct"/>). A check mlr makes
/// only in the second pass, such as a regex that does not compile, belongs in the construct step, which throws
/// <see cref="VerbStoppedException"/>.
/// </summary>
public sealed class VerbParseResult
{
    private readonly Func<VerbSurroundings, IRecordTransformer>? construct;

    private VerbParseResult(VerbParseOutcome outcome, Func<VerbSurroundings, IRecordTransformer>? construct = null)
    {
        this.Outcome = outcome;
        this.construct = construct;
    }

    /// <summary>Gets how the reading ended.</summary>
    public VerbParseOutcome Outcome { get; }

    /// <summary>Gets the index just after the verb's last argument, when <see cref="Outcome"/> is <see cref="VerbParseOutcome.Parsed"/>.</summary>
    public int NextArgumentIndex { get; private init; }

    /// <summary>Gets what mlr writes to standard output: the verb's usage when help was asked for, otherwise nothing.</summary>
    public string StandardOutput { get; private init; } = string.Empty;

    /// <summary>Gets what mlr writes to standard error when a flag was wrong, final newline included, otherwise nothing.</summary>
    public string StandardError { get; private init; } = string.Empty;

    /// <summary>Gets the exit code when the run stops here: 0 for help, 1 for a wrong flag, 2 where mlr panics.</summary>
    public int ExitCode { get; private init; }

    /// <summary>Makes the result of a verb that took its flags.</summary>
    /// <param name="nextArgumentIndex">The index just after the verb's last argument.</param>
    /// <param name="construct">Makes the transformer the flags describe; it runs only once every verb's flags were good.</param>
    /// <returns>The result.</returns>
    public static VerbParseResult Parsed(int nextArgumentIndex, Func<VerbSurroundings, IRecordTransformer> construct)
    {
        ArgumentNullException.ThrowIfNull(construct);
        return new(VerbParseOutcome.Parsed, construct) { NextArgumentIndex = nextArgumentIndex };
    }

    /// <summary>Makes the result of a verb asked for its help.</summary>
    /// <param name="usage">The verb's usage.</param>
    /// <returns>The result.</returns>
    public static VerbParseResult Help(string usage) => new(VerbParseOutcome.HelpRequested) { StandardOutput = usage };

    /// <summary>Makes the result of a verb that refused its flags, exit 1.</summary>
    /// <param name="message">Everything mlr writes to standard error but the final newline, such as <c>mlr sub: -f option is required.</c>.</param>
    /// <returns>The result.</returns>
    public static VerbParseResult Failed(string message) => new(VerbParseOutcome.Failed) { StandardError = message + "\n", ExitCode = 1 };

    /// <summary>
    /// Makes the result where mlr reads past the end of its command line and panics, exit 2: the panic's first line,
    /// without Go's goroutine trace (ADR-0124).
    /// </summary>
    /// <param name="index">The index Go read, counted with the program's name at 0.</param>
    /// <returns>The result.</returns>
    public static VerbParseResult ReadPastTheEnd(int index) =>
        new(VerbParseOutcome.Failed) { StandardError = $"panic: runtime error: index out of range [{index}] with length {index}\n", ExitCode = 2 };

    /// <summary>Makes the transformer the flags describe.</summary>
    /// <param name="surroundings">What the verb may reach outside its records and flags.</param>
    /// <returns>A new transformer.</returns>
    /// <exception cref="InvalidOperationException">The reading did not end in <see cref="VerbParseOutcome.Parsed"/>.</exception>
    /// <exception cref="VerbStoppedException">mlr stops while it constructs the verb.</exception>
    public IRecordTransformer Construct(VerbSurroundings surroundings)
    {
        ArgumentNullException.ThrowIfNull(surroundings);
        return this.construct is null
            ? throw new InvalidOperationException($"A verb whose flags ended in {this.Outcome} cannot be constructed.")
            : this.construct(surroundings);
    }
}
