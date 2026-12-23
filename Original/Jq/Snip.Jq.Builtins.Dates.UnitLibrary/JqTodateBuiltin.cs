using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Dates;

/// <summary>builtin.jq's <c>def todate: todateiso8601;</c>.</summary>
/// <param name="library">The C library whose <c>strftime</c> answers.</param>
internal sealed class JqTodateBuiltin(JqCLibrary library) : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "todate";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        return JqStrftimeBuiltin.Format(library, input, new JqString(JqTodateIso8601Builtin.Iso8601Format));
    }
}
