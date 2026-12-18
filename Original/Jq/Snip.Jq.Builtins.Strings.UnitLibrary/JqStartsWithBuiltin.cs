using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Strings;

/// <summary>
/// jq's <c>startswith(s)</c>: whether the input string begins with s.
/// </summary>
internal sealed class JqStartsWithBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "startswith";

    /// <inheritdoc/>
    public int Arity => 1;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        if (input is not JqString text || arguments[0] is not JqString prefix)
        {
            throw new JqError("startswith() requires string inputs");
        }

        return text.Value.StartsWith(prefix.Value, StringComparison.Ordinal) ? JqValue.True : JqValue.False;
    }
}
