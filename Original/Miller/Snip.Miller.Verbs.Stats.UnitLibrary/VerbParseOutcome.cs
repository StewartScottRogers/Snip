using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats;

/// <summary>
/// What parsing one verb's flags on mlr's command line gave: a transformer and where the next
/// argument starts, a request for the verb's usage text, or Miller's error message.
/// </summary>
public sealed record VerbParseOutcome
{
    private VerbParseOutcome()
    {
    }

    /// <summary>Gets the transformer the flags made, or <see langword="null"/> on help or error.</summary>
    public IRecordTransformer? Transformer { get; private init; }

    /// <summary>Gets the index of the first argument after the verb's flags (the next <c>then</c>, a file name or <c>--</c>).</summary>
    public int NextArgumentIndex { get; private init; }

    /// <summary>Gets a value indicating whether <c>-h</c> or <c>--help</c> asked for the verb's usage text, which mlr prints on standard output before exiting 0.</summary>
    public bool IsHelpRequest { get; private init; }

    /// <summary>Gets the text mlr 6.24.0 prints on standard error, without its final line feed, or <see langword="null"/> when parsing succeeded.</summary>
    public string? ErrorMessage { get; private init; }

    /// <summary>Gets the exit code mlr 6.24.0 gives for <see cref="ErrorMessage"/>: 1, or 2 where Go panics.</summary>
    public int ExitCode { get; private init; }

    /// <summary>Makes the outcome of flags that parsed.</summary>
    /// <param name="transformer">The transformer the flags made.</param>
    /// <param name="nextArgumentIndex">The index of the first argument after the flags.</param>
    /// <returns>The outcome.</returns>
    public static VerbParseOutcome Parsed(IRecordTransformer transformer, int nextArgumentIndex)
    {
        ArgumentNullException.ThrowIfNull(transformer);
        return new VerbParseOutcome { Transformer = transformer, NextArgumentIndex = nextArgumentIndex };
    }

    /// <summary>Makes the outcome of <c>-h</c> or <c>--help</c>.</summary>
    /// <returns>The outcome.</returns>
    public static VerbParseOutcome HelpRequested() => new() { IsHelpRequest = true };

    /// <summary>Makes the outcome of flags mlr refuses.</summary>
    /// <param name="errorMessage">Miller's message, without its final line feed.</param>
    /// <param name="exitCode">Miller's exit code.</param>
    /// <returns>The outcome.</returns>
    public static VerbParseOutcome Failed(string errorMessage, int exitCode = 1)
    {
        ArgumentNullException.ThrowIfNull(errorMessage);
        return new VerbParseOutcome { ErrorMessage = errorMessage, ExitCode = exitCode };
    }
}
