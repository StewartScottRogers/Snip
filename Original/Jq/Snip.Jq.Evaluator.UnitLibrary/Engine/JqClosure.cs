using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// A jq function or filter argument together with the scope it was written in, so it sees the variables and
/// functions defined where it appears rather than where it is called.
/// </summary>
/// <param name="parameters">The parameters a function takes; none for a filter argument.</param>
/// <param name="body">The body.</param>
/// <param name="scope">The scope the body runs in, before parameters are bound.</param>
internal sealed class JqClosure(IReadOnlyList<JqParameter> parameters, JqNode body, JqScope scope)
{
    /// <summary>Gets the parameters.</summary>
    public IReadOnlyList<JqParameter> Parameters { get; } = parameters;

    /// <summary>Gets the body.</summary>
    public JqNode Body { get; } = body;

    /// <summary>Gets or sets the scope the body runs in; a function's own scope includes the function, for recursion.</summary>
    public JqScope Scope { get; set; } = scope;
}
