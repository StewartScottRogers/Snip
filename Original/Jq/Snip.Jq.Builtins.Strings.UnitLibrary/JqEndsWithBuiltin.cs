using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Strings;

/// <summary>
/// jq's <c>endswith(s)</c>: whether the input string ends with s.
/// </summary>
internal sealed class JqEndsWithBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "endswith";

    /// <inheritdoc/>
    public int Arity => 1;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        if (input is not JqString text || arguments[0] is not JqString suffix)
        {
            throw new JqError("endswith() requires string inputs");
        }

        return text.Value.EndsWith(suffix.Value, StringComparison.Ordinal) ? JqValue.True : JqValue.False;
    }
}
