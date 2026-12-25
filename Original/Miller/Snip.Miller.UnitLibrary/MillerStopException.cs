namespace Snip.Miller;

/// <summary>
/// A failure where mlr 6.24.0 stops from inside the record stream, such as <c>join</c>'s left file not opening. The run
/// writes <see cref="StandardErrorText"/> and exits with <see cref="ExitCode"/>.
/// </summary>
internal sealed class MillerStopException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="MillerStopException"/> class.</summary>
    public MillerStopException()
        : this("mlr: stopped.\n")
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MillerStopException"/> class.</summary>
    /// <param name="standardErrorText">What mlr writes on standard error, final newline included.</param>
    public MillerStopException(string standardErrorText)
        : base(standardErrorText)
    {
        this.StandardErrorText = standardErrorText;
    }

    /// <summary>Initializes a new instance of the <see cref="MillerStopException"/> class.</summary>
    /// <param name="standardErrorText">What mlr writes on standard error, final newline included.</param>
    /// <param name="innerException">The failure behind it.</param>
    public MillerStopException(string standardErrorText, Exception innerException)
        : base(standardErrorText, innerException)
    {
        this.StandardErrorText = standardErrorText;
    }

    /// <summary>Gets the exit code: 1, or 2 where mlr panics.</summary>
    public int ExitCode { get; init; } = 1;

    /// <summary>
    /// Gets a value indicating whether mlr ends the stream for the verbs after the one that failed, so that what they were
    /// given is still written: true for <c>tee</c>, <c>split</c> and <c>join</c>'s left file. Otherwise the output in flight is lost.
    /// </summary>
    public bool EndsLaterVerbs { get; init; }

    /// <summary>
    /// Gets a value indicating whether the writer stopped at a record: one with a field that holds an error, with <c>-x</c>, or one the format cannot take. The records before it are
    /// kept, and the verbs still have the rest of the batch.
    /// </summary>
    public bool IsDataError { get; init; }

    /// <summary>Gets what mlr writes on standard error, final newline included.</summary>
    public string StandardErrorText { get; }
}
