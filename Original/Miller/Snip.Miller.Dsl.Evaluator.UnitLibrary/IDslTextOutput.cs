namespace Snip.Miller.Dsl.Evaluator;

/// <summary>
/// Where <c>print</c>, <c>printn</c>, <c>eprint</c>, <c>eprintn</c>, <c>dump</c> and <c>edump</c> write,
/// and where <c>tee</c> and <c>emit</c> redirected to <c>stdout</c> or <c>stderr</c> write at end of
/// stream. mlr 6.24.0 sends standard-output text down the record stream, so the record writer must
/// write the records emitted before it first: the host keeps that order.
/// </summary>
public interface IDslTextOutput
{
    /// <summary>Writes text on standard output, in its place among the records written so far.</summary>
    /// <param name="text">The text, its terminator included.</param>
    void WriteStandardOutput(string text);

    /// <summary>
    /// Writes text on standard output at once, ahead of the records the host's writer still holds: what
    /// <c>tee &gt; stdout</c> and <c>emit &gt; stdout</c> buffered, which mlr writes when the stream ends,
    /// before its record writer's last output.
    /// </summary>
    /// <param name="text">The text.</param>
    void WriteStandardOutputAheadOfRecords(string text);

    /// <summary>Writes text on standard error at once.</summary>
    /// <param name="text">The text, its terminator included.</param>
    void WriteStandardError(string text);

    /// <summary>Writes a message of Miller's own on standard error at once: unlike what the program writes, the host may change it for a terminal.</summary>
    /// <param name="text">The message, its line feed included.</param>
    void WriteErrorMessage(string text);
}
