using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Dates;

/// <summary>builtin.jq's <c>def todate: todateiso8601;</c>.</summary>
/// <param name="conversions">The local time zone <c>strftime</c> takes.</param>
internal sealed class JqTodateBuiltin(JqTimeConversions conversions) : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "todate";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        return JqStrftimeBuiltin.Format(conversions, input, new JqString(JqTodateIso8601Builtin.Iso8601Format));
    }
}
