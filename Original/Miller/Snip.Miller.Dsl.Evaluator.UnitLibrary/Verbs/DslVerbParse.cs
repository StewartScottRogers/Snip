namespace Snip.Miller.Dsl.Evaluator.Verbs;

/// <summary>The answer of parsing <c>put</c> or <c>filter</c>.</summary>
/// <param name="Outcome">What parsing came to.</param>
/// <param name="End">The index after the verb's arguments, when parsed.</param>
/// <param name="Transformer">The transformer, when parsed.</param>
/// <param name="StandardOutputText">What the verb printed while parsing: <c>-v</c>, <c>-p</c>, <c>-d</c>, <c>-D</c>, <c>-E</c>, <c>--explain</c> or the help.</param>
/// <param name="StandardErrorText">What the verb wrote on standard error (warnings, then any error), final newline included, or empty.</param>
/// <param name="ExitCode">The exit code when parsing ends the run.</param>
public sealed record DslVerbParse(
    DslVerbParseOutcome Outcome,
    int End,
    IRecordTransformer? Transformer,
    string StandardOutputText,
    string StandardErrorText,
    int ExitCode)
{
    /// <summary>Makes the answer for a verb ready to run.</summary>
    /// <param name="end">The index after the verb's arguments.</param>
    /// <param name="transformer">The transformer.</param>
    /// <param name="standardOutputText">What the verb printed while parsing.</param>
    /// <param name="standardErrorText">What the verb wrote on standard error while parsing: the <c>-w</c> warnings, or empty.</param>
    /// <returns>The answer.</returns>
    public static DslVerbParse Parsed(int end, IRecordTransformer transformer, string standardOutputText, string standardErrorText) =>
        new(DslVerbParseOutcome.Parsed, end, transformer, standardOutputText, standardErrorText, 0);

    /// <summary>Makes the answer for <c>-h</c> or <c>--help</c>.</summary>
    /// <param name="usage">The help text.</param>
    /// <returns>The answer.</returns>
    public static DslVerbParse HelpRequested(string usage) => new(DslVerbParseOutcome.HelpRequested, 0, null, usage, string.Empty, 0);

    /// <summary>Makes the answer for <c>-X</c> or <c>--explain</c>, which end the run after parsing.</summary>
    /// <param name="standardOutputText">What the verb printed.</param>
    /// <param name="standardErrorText">What the verb wrote on standard error.</param>
    /// <returns>The answer.</returns>
    public static DslVerbParse Exited(string standardOutputText, string standardErrorText) =>
        new(DslVerbParseOutcome.Exited, 0, null, standardOutputText, standardErrorText, 0);

    /// <summary>Makes the answer for an error.</summary>
    /// <param name="standardOutputText">What the verb printed before the error.</param>
    /// <param name="standardErrorText">The error text, final newline included.</param>
    /// <returns>The answer.</returns>
    public static DslVerbParse Failed(string standardOutputText, string standardErrorText) =>
        new(DslVerbParseOutcome.Failed, 0, null, standardOutputText, standardErrorText, 1);
}
