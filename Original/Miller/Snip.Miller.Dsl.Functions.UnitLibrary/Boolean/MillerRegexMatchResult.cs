namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

/// <summary>What <c>=~</c> or <c>!=~</c> gives: the value, and the captures <c>\0</c> to <c>\9</c> it sets.</summary>
/// <param name="Value">The operator's value: a boolean, or absent or an error passed through.</param>
/// <param name="Captures">
/// Ten strings, <c>\0</c> (the whole match) to <c>\9</c>, empty where the regex has no such group or it
/// did not take part; all empty when the regex did not match. <see langword="null"/> when no match was
/// tried (an operand absent or an error, or a regex that is not a string), which leaves the captures as they were.
/// </param>
public sealed record MillerRegexMatchResult(MillerValue Value, IReadOnlyList<string>? Captures);
