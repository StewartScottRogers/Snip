namespace Snip.Miller.Verbs.Output;

/// <summary>
/// mlr 6.24.0 stops the run from inside <c>tee</c> or <c>split</c>: what it writes to cannot be opened, or did not take
/// every record. Records the verb had already passed on are still written, unless mlr panics (<see cref="ExitCode"/> 2).
/// </summary>
public sealed class OutputVerbStoppedException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="OutputVerbStoppedException"/> class.</summary>
    public OutputVerbStoppedException()
        : this("mlr: stopped.\n")
    {
    }

    /// <summary>Initializes a new instance of the <see cref="OutputVerbStoppedException"/> class.</summary>
    /// <param name="standardErrorText">What mlr writes to standard error, final newline included.</param>
    public OutputVerbStoppedException(string standardErrorText)
        : base(standardErrorText)
    {
        this.StandardErrorText = standardErrorText;
    }

    /// <summary>Initializes a new instance of the <see cref="OutputVerbStoppedException"/> class.</summary>
    /// <param name="standardErrorText">What mlr writes to standard error, final newline included.</param>
    /// <param name="innerException">The failure behind it.</param>
    public OutputVerbStoppedException(string standardErrorText, Exception innerException)
        : base(standardErrorText, innerException)
    {
        this.StandardErrorText = standardErrorText;
    }

    /// <summary>Gets what mlr writes to standard error, final newline included.</summary>
    public string StandardErrorText { get; }

    /// <summary>Gets the exit code: 1, or 2 where mlr panics.</summary>
    public int ExitCode { get; init; } = 1;
}
