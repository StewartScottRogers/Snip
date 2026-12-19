using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// builtin.c's <c>type_error</c> and <c>type_error2</c>: a jq error naming one or two values by kind and truncated
/// JSON, then what cannot be done with them.
/// </summary>
internal static class JqTypeErrors
{
    /// <summary>Gets <c>KIND (JSON) MESSAGE</c>, as <c>string ("a") has no keys</c>.</summary>
    public static JqError For(JqValue value, string message) => new($"{JqValueText.Describe(value)} {message}");

    /// <summary>Gets <c>KIND (JSON) and KIND (JSON) MESSAGE</c>.</summary>
    public static JqError For(JqValue first, JqValue second, string message)
    {
        return new JqError($"{JqValueText.Describe(first)} and {JqValueText.Describe(second)} {message}");
    }
}
