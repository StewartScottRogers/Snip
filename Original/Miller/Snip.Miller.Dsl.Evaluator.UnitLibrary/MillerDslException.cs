namespace Snip.Miller.Dsl.Evaluator;

/// <summary>
/// Thrown where mlr 6.24.0 stops a <c>put</c> or <c>filter</c> program: a program that does not
/// parse or is not allowed (found when the verb is built), or a runtime error such as a type gate
/// that refuses a value or a failed type assertion. A host's <see cref="IDslRecordWriters"/> also throws it
/// for a format snip has not ported yet. The caller writes <see cref="StandardErrorText"/> on standard error
/// and exits with <see cref="ExitCode"/>.
/// </summary>
public sealed class MillerDslException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="MillerDslException"/> class.</summary>
    public MillerDslException()
        : this("mlr: the DSL program failed.\n")
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MillerDslException"/> class.</summary>
    /// <param name="standardErrorText">Everything mlr writes on standard error, final newline included.</param>
    public MillerDslException(string standardErrorText)
        : base(standardErrorText)
    {
        StandardErrorText = standardErrorText;
    }

    /// <summary>Initializes a new instance of the <see cref="MillerDslException"/> class.</summary>
    /// <param name="standardErrorText">Everything mlr writes on standard error, final newline included.</param>
    /// <param name="innerException">The error behind it.</param>
    public MillerDslException(string standardErrorText, Exception innerException)
        : base(standardErrorText, innerException)
    {
        StandardErrorText = standardErrorText;
    }

    /// <summary>Gets everything mlr 6.24.0 writes on standard error, final newline included.</summary>
    public string StandardErrorText { get; }

    /// <summary>
    /// Gets a value indicating whether mlr 6.24.0 writes the records and <c>print</c> text produced
    /// before the error: true for a statement's error, which Miller returns before it exits; false
    /// for the failures where Miller exits at once and loses the batch of output in flight.
    /// </summary>
    public bool WritesEarlierOutput { get; init; }

    /// <summary>Gets the exit code: 1, as mlr 6.24.0 ends; 2 where mlr panics, or where snip stops for something it has not ported yet (ADR-0168).</summary>
    public int ExitCode { get; init; } = 1;

    /// <summary>Makes the exception for one of Miller's own <c>mlr: </c> lines.</summary>
    /// <param name="message">The text after <c>mlr: </c>, without a newline.</param>
    /// <returns>The exception.</returns>
    internal static MillerDslException ForMessage(string message) => new("mlr: " + message + "\n");
}
