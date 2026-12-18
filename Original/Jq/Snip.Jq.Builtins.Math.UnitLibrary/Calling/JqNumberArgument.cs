using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Math.Calling;

/// <summary>
/// Reads the double a libm builtin passes to its C function, raising builtin.c's <c>number required</c> type error
/// for any value that is not a number.
/// </summary>
internal static class JqNumberArgument
{
    /// <summary>Gets a number's double.</summary>
    /// <param name="value">The input or argument.</param>
    /// <returns>The double.</returns>
    /// <exception cref="JqError">The value is not a number: <c>KIND (JSON) number required</c>.</exception>
    public static double Read(JqValue value)
    {
        return value is JqNumber number ? number.Value : throw new JqError($"{JqValueDescription.Describe(value)} number required");
    }
}
