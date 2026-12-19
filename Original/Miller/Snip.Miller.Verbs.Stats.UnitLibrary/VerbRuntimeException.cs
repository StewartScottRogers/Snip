namespace Snip.Miller.Verbs.Stats;

/// <summary>
/// Thrown by a stats verb's transformer where mlr 6.24.0 stops in the middle of the record stream:
/// stats2 meeting a value that is not a number, step meeting an EWMA weight it cannot read, top
/// with a negative count. The caller writes <see cref="StandardErrorText"/> and exits with
/// <see cref="ExitCode"/>.
/// </summary>
public sealed class VerbRuntimeException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="VerbRuntimeException"/> class.</summary>
    public VerbRuntimeException()
        : this(string.Empty, 1)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="VerbRuntimeException"/> class.</summary>
    /// <param name="message">The text for standard error, exactly as mlr writes it.</param>
    public VerbRuntimeException(string message)
        : this(message, 1)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="VerbRuntimeException"/> class.</summary>
    /// <param name="message">The text for standard error, exactly as mlr writes it.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public VerbRuntimeException(string message, Exception innerException)
        : base(message, innerException)
    {
        this.StandardErrorText = message;
        this.ExitCode = 1;
    }

    /// <summary>Initializes a new instance of the <see cref="VerbRuntimeException"/> class.</summary>
    /// <param name="standardErrorText">The text for standard error, exactly as mlr writes it, final line feed included where mlr writes one.</param>
    /// <param name="exitCode">mlr's exit code.</param>
    public VerbRuntimeException(string standardErrorText, int exitCode)
        : base(standardErrorText)
    {
        this.StandardErrorText = standardErrorText;
        this.ExitCode = exitCode;
    }

    /// <summary>Gets the text for standard error, exactly as mlr 6.24.0 writes it.</summary>
    public string StandardErrorText { get; }

    /// <summary>Gets mlr 6.24.0's exit code.</summary>
    public int ExitCode { get; }
}
