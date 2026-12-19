namespace Snip.Miller.Dsl.Evaluator.Verbs;

/// <summary>Parses <c>put</c>'s or <c>filter</c>'s flags and DSL expression and builds its transformer.</summary>
/// <param name="arguments">The command line after the program name, bundled short flags already split.</param>
/// <param name="verbIndex">The index of the verb's name in <paramref name="arguments"/>.</param>
/// <param name="environment">The seams the program reads and writes.</param>
/// <returns>The answer.</returns>
public delegate DslVerbParse DslVerbParser(IReadOnlyList<string> arguments, int verbIndex, DslVerbEnvironment environment);
