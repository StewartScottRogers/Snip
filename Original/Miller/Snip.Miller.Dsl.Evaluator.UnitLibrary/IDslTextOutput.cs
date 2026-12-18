namespace Snip.Miller.Dsl.Evaluator;

/// <summary>
/// Where <c>print</c>, <c>printn</c>, <c>eprint</c> and <c>eprintn</c> write. mlr 6.24.0 sends
/// standard-output text down the record stream, so the record writer must write the records
/// emitted before it first: the host keeps that order.
/// </summary>
public interface IDslTextOutput
{
    /// <summary>Writes text on standard output, in its place among the records written so far.</summary>
    /// <param name="text">The text, its terminator included.</param>
    void WriteStandardOutput(string text);

    /// <summary>Writes text on standard error at once.</summary>
    /// <param name="text">The text, its terminator included.</param>
    void WriteStandardError(string text);
}
