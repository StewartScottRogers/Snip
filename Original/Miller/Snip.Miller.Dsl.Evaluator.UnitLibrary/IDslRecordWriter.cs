namespace Snip.Miller.Dsl.Evaluator;

/// <summary>
/// Writes the records <c>tee</c> and <c>emit</c> redirect, in the output format the main flags and
/// <c>put</c>'s or <c>filter</c>'s own writer flags give (mlr 6.24.0's <c>IRecordWriter</c>).
/// </summary>
public interface IDslRecordWriter
{
    /// <summary>
    /// Gets the separator a redirected <c>emit</c> flattens nested maps and arrays with before writing,
    /// or <see langword="null"/> when this format keeps them (JSON), as Go's <c>DecideFinalFlatten</c> decides.
    /// </summary>
    string? FlattenSeparator { get; }

    /// <summary>Writes one record.</summary>
    /// <param name="record">The record.</param>
    /// <param name="output">Where to write it.</param>
    void WriteRecord(MillerMap record, TextWriter output);

    /// <summary>Writes what the format writes after the last record (a closing bracket, a held table).</summary>
    /// <param name="output">Where to write it.</param>
    void EndOfStream(TextWriter output);
}
