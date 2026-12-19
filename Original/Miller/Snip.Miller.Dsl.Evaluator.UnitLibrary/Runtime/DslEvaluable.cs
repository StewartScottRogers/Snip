namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>A compiled expression: it computes a value from the program's state.</summary>
/// <param name="state">The running program's state.</param>
/// <returns>The value.</returns>
internal delegate MillerValue DslEvaluable(DslState state);
