namespace Snip.Miller.Dsl.Functions;

/// <summary>
/// A function literal (or named user-defined function) passed to a higher-order function such as
/// <c>apply</c> or <c>sort</c>. The evaluator supplies it, so this library never references the evaluator.
/// </summary>
/// <param name="arguments">The values to call the function literal with.</param>
/// <returns>The value the function literal returns.</returns>
public delegate MillerValue MillerFunctionCallback(IReadOnlyList<MillerValue> arguments);
