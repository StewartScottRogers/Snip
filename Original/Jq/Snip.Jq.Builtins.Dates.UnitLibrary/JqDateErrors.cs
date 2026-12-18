using Snip.Jq.Evaluator.Engine;

namespace Snip.Jq.Builtins.Dates;

/// <summary>The jq errors more than one date builtin raises, in jq-1.8.2's words.</summary>
internal static class JqDateErrors
{
    /// <summary>Gets the error <c>gmtime</c> and <c>localtime</c> raise for seconds the runtime cannot convert.</summary>
    /// <returns>The error.</returns>
    public static JqError CannotConvertSeconds() => new("error converting number of seconds since epoch to datetime");
}
