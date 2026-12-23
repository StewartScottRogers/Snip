using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>halt_error(code)</c>: stops the program with the code truncated to an integer, the host reporting the input
/// on stderr; a code that is not a number is an error.
/// </summary>
internal sealed class JqHaltErrorBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "halt_error";

    /// <inheritdoc/>
    public int Arity => 1;

    /// <summary>
    /// Truncates a number to an integer as C does in jq-1.8.2's x64 build: the least integer for a value out of range
    /// or not-a-number, where C#'s own conversion gives the nearest integer or 0.
    /// </summary>
    public static int TruncateToInteger(double code)
    {
        double whole = Math.Truncate(code);
        return whole is >= int.MinValue and <= int.MaxValue ? (int)whole : int.MinValue;
    }

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        throw arguments[0] is JqNumber code
            ? new JqHalt(TruncateToInteger(code.Value), input)
            : JqTypeErrors.For(input, "halt_error/1: number required");
    }
}
