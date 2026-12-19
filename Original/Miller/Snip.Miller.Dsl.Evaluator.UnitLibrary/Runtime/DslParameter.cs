namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>One parameter of a function or subroutine: its name and declared type (<c>any</c> when untyped).</summary>
/// <param name="Name">The parameter's name.</param>
/// <param name="TypeName">The declared type.</param>
internal sealed record DslParameter(string Name, string TypeName);
