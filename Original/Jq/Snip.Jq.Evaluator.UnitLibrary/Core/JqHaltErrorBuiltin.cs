using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>halt_error(code)</c>: stops the program, the host reporting the input on stderr and exiting with the code
/// truncated to an integer (0 when it is not positive or does not fit one); a code that is not a number is an error.
/// </summary>
internal sealed class JqHaltErrorBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "halt_error";

    /// <inheritdoc/>
    public int Arity => 1;

    /// <summary>
    /// Gets the exit code jq's <c>exit(r &gt; 0 ? r : 0)</c> gives for a number: C's truncation to an integer, which
    /// gives the least integer for a value out of range or not-a-number.
    /// </summary>
    public static int ExitCode(double code)
    {
        double whole = Math.Truncate(code);
        return whole > 0 && whole <= int.MaxValue ? (int)whole : 0;
    }

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        throw arguments[0] is JqNumber code
            ? new JqHalt(ExitCode(code.Value), input)
            : JqTypeErrors.For(input, "halt_error/1: number required");
    }
}
