namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// Raised when a program recurses deeper than <see cref="JqRunContext.GeneratorLimit"/> allows. It stands for jq's own end when
/// its stack cannot grow, <c>jq: error: cannot allocate memory</c> and an abort: <c>try</c> does not catch it, and the host
/// writes the message and ends the run.
/// </summary>
public sealed class JqStackExhausted : Exception
{
    /// <summary>Initializes a new instance of the <see cref="JqStackExhausted"/> class.</summary>
    public JqStackExhausted()
        : base("jq: error: cannot allocate memory")
    {
    }
}
