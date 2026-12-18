namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// A statement's runtime error, which mlr 6.24.0 returns as a Go <c>error</c> rather than exiting
/// at once: an assignment Miller refuses, a condition that is not boolean, a type gate. At top level
/// it stops the program with the message, after <c>mlr: </c> unless it starts with it; inside a
/// function it makes the function return error.
/// </summary>
internal sealed class DslRuntimeException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="DslRuntimeException"/> class.</summary>
    /// <param name="message">Miller's message, without a newline (and mostly without <c>mlr: </c>).</param>
    public DslRuntimeException(string message)
        : base(message)
    {
    }

    /// <summary>Gives the exception that stops the program with this error.</summary>
    /// <returns>The exception, whose text is <c>mlr: </c>, the message and a newline.</returns>
    public MillerDslException ToStop() =>
        new((this.Message.StartsWith("mlr: ", StringComparison.Ordinal) ? this.Message : "mlr: " + this.Message) + "\n", this) { WritesEarlierOutput = true };
}
