namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>A compiled statement: it runs against the program's state.</summary>
/// <param name="state">The running program's state.</param>
/// <returns>How the statement leaves its block early, or <see langword="null"/> to go on.</returns>
internal delegate DslBlockExit? DslExecutable(DslState state);
