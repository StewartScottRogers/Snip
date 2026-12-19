using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

/// <summary>The answer of a <see cref="BasicVerbParser"/>: the verb's transformer and where its flags end, its help, or its error.</summary>
/// <param name="Outcome">What happened.</param>
/// <param name="End">For <see cref="VerbParseOutcome.Parsed"/>, the index just after the verb's last argument.</param>
/// <param name="Transformer">For <see cref="VerbParseOutcome.Parsed"/>, the verb's record transformer.</param>
/// <param name="ErrorText">For <see cref="VerbParseOutcome.Failed"/>, everything mlr 6.24.0 writes on standard error, newline included.</param>
/// <param name="ExitCode">The exit code Miller ends with when the verb does not run: 0 for help, 1 for an error, 2 where mlr 6.24.0 panics.</param>
public sealed record VerbParse(VerbParseOutcome Outcome, int End, IRecordTransformer? Transformer, string? ErrorText, int ExitCode)
{
    /// <summary>Makes the answer of a verb that took its flags.</summary>
    /// <param name="end">The index just after the verb's last argument.</param>
    /// <param name="transformer">The verb's record transformer.</param>
    /// <returns>The answer.</returns>
    public static VerbParse Parsed(int end, IRecordTransformer transformer) => new(VerbParseOutcome.Parsed, end, transformer, null, 0);

    /// <summary>Makes the answer of a verb asked for its help.</summary>
    /// <returns>The answer.</returns>
    public static VerbParse HelpRequested() => new(VerbParseOutcome.HelpRequested, 0, null, null, 0);

    /// <summary>Makes the answer of a verb that rejected its flags with one message line.</summary>
    /// <param name="message">The message, such as <c>mlr sort: option "-q" not recognized</c>.</param>
    /// <returns>The answer, exit code 1.</returns>
    public static VerbParse Failed(string message) => new(VerbParseOutcome.Failed, 0, null, message + "\n", 1);

    /// <summary>Makes the answer of a verb that wrote its usage on standard error before its message, as <c>head</c> and <c>tail</c> do.</summary>
    /// <param name="usage">The verb's usage text.</param>
    /// <param name="message">The message line.</param>
    /// <returns>The answer, exit code 1.</returns>
    public static VerbParse FailedAfterUsage(string usage, string message) => new(VerbParseOutcome.Failed, 0, null, usage + message + "\n", 1);

    /// <summary>
    /// Makes the answer where mlr 6.24.0 reads past the end of its command line and panics. Snip
    /// writes the panic's first line and exits 2 as Miller does, without Go's goroutine trace (ADR-0124).
    /// </summary>
    /// <param name="index">The index Go read, counted in Miller's <c>argv</c> (the program name is index 0).</param>
    /// <returns>The answer, exit code 2.</returns>
    public static VerbParse IndexOutOfRange(int index) =>
        new(VerbParseOutcome.Failed, 0, null, $"panic: runtime error: index out of range [{index}] with length {index}\n", 2);
}
