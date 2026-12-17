using System.Globalization;

namespace Snip.Miller.Dsl.Functions.TypingFunctions;

/// <summary>
/// Thrown when an <c>asserting_*</c> function's check fails. mlr 6.24.0 then writes
/// <see cref="Exception.Message"/> followed by the record's location (<see cref="DescribeFailure"/>) and a
/// newline to standard error and exits with status 1. The function cannot see the record, so the evaluator,
/// which knows <c>NR</c>, <c>FNR</c> and <c>FILENAME</c>, adds the location.
/// </summary>
public sealed class MillerTypeAssertionException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="MillerTypeAssertionException"/> class.</summary>
    public MillerTypeAssertionException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MillerTypeAssertionException"/> class.</summary>
    /// <param name="message">Miller's error line without its location, such as <c>mlr: is_int type-assertion failed</c>.</param>
    public MillerTypeAssertionException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MillerTypeAssertionException"/> class.</summary>
    /// <param name="message">Miller's error line without its location.</param>
    /// <param name="innerException">The error behind it.</param>
    public MillerTypeAssertionException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// Gives Miller's whole error line for the failure, such as
    /// <c>mlr: is_int type-assertion failed at NR=2 FNR=2 FILENAME=in.csv</c>. In a <c>begin</c> or
    /// <c>end</c> block, or with <c>mlr -n</c>, Miller gives <c>NR=0 FNR=0 FILENAME=(stdin)</c>.
    /// </summary>
    /// <param name="recordNumber">The record number across all files (<c>NR</c>).</param>
    /// <param name="fileRecordNumber">The record number within its file (<c>FNR</c>).</param>
    /// <param name="fileName">The file name (<c>FILENAME</c>).</param>
    /// <returns>The error line, without a newline.</returns>
    public string DescribeFailure(long recordNumber, long fileRecordNumber, string fileName) =>
        string.Create(CultureInfo.InvariantCulture, $"{this.Message} at NR={recordNumber} FNR={fileRecordNumber} FILENAME={fileName}");
}
