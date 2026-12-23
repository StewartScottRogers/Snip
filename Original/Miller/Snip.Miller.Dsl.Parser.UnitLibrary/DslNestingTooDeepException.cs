namespace Snip.Miller.Dsl.Parser;

/// <summary>
/// Thrown by <see cref="DslCallStack"/> when a Miller DSL program nests, or its functions call each other,
/// more deeply than snip follows. <see cref="Exception.Message"/> is the text for standard error, its
/// newline included: snip's own (ADR-0254), since mlr 6.24.0 goes on until Go's own stack limit.
/// </summary>
public sealed class DslNestingTooDeepException : Exception
{
    /// <summary>Creates the exception.</summary>
    public DslNestingTooDeepException()
        : base("mlr: the DSL program nests or recurses too deeply.\n")
    {
    }
}
