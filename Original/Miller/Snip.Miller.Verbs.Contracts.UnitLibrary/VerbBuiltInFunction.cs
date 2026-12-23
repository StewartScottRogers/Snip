namespace Snip.Miller.Verbs.Contracts;

/// <summary>One of the DSL's built-in functions or operators, as a verb calls it.</summary>
/// <param name="arguments">The arguments, in order.</param>
/// <returns>The value the function gives.</returns>
public delegate MillerValue VerbBuiltInFunction(params IReadOnlyList<MillerValue> arguments);
