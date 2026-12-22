namespace Snip.Miller.Dsl.Parser;

/// <summary>
/// Thrown when a Miller DSL program parses but breaks one of the rules <see cref="DslProgramValidator"/>
/// checks. <see cref="Exception.Message"/> is the text mlr 6.24.0 writes to standard error for it: one
/// <c>mlr: </c> line, its newline included.
/// </summary>
public sealed class DslValidationException : Exception
{
    /// <summary>Creates the exception from the rule's text.</summary>
    /// <param name="brokenRule">The text after <c>mlr: </c>, such as <c>begin blocks can only be at top level</c>.</param>
    public DslValidationException(string brokenRule)
        : base("mlr: " + brokenRule + "\n")
    {
    }
}
