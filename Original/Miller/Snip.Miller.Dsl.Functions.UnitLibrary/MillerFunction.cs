namespace Snip.Miller.Dsl.Functions;

/// <summary>The implementation of one Miller built-in function: it computes the call's value.</summary>
/// <param name="call">The call: its arguments, any function-literal arguments, and the context.</param>
/// <returns>The value the call gives.</returns>
public delegate MillerValue MillerFunction(MillerFunctionCall call);
