using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Dates;

/// <summary>builtin.jq's <c>def todateiso8601: strftime("%Y-%m-%dT%H:%M:%SZ");</c>.</summary>
/// <param name="conversions">The local time zone <c>strftime</c> takes.</param>
internal sealed class JqTodateIso8601Builtin(JqTimeConversions conversions) : IJqBuiltin
{
    /// <summary>The format jq's ISO 8601 builtins use.</summary>
    public const string Iso8601Format = "%Y-%m-%dT%H:%M:%SZ";

    /// <inheritdoc/>
    public string Name => "todateiso8601";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        return JqStrftimeBuiltin.Format(conversions, input, new JqString(Iso8601Format));
    }
}
