namespace Snip.Miller;

/// <summary>
/// A failure where mlr 6.24.0 exits at once from inside the record stream, losing the batch of output in flight, such
/// as <c>join</c>'s left file not opening. The run writes <see cref="StandardErrorText"/> and exits 1.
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

    /// <summary>Gets what mlr writes on standard error, final newline included.</summary>
    public string StandardErrorText { get; }
}
