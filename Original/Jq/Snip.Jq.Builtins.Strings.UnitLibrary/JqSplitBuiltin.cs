using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Strings;

/// <summary>
/// jq's <c>split(s)</c> (<c>jv_string_split</c>): the input string cut at every occurrence of s, an empty string
/// giving no parts and an empty s giving one part per code point.
/// </summary>
internal sealed class JqSplitBuiltin : JqCancellableBuiltin
{
    /// <inheritdoc/>
    public override string Name => "split";

    /// <inheritdoc/>
    public override int Arity => 1;

    /// <inheritdoc/>
    public override JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments, CancellationToken cancellation)
    {
        if (input is not JqString text || arguments[0] is not JqString separator)
        {
            throw new JqError("split input and separator must be strings");
        }

        return new JqArray(JqTextSearch.Split(text.Value, separator.Value, cancellation).Select(part => (JqValue)new JqString(part)));
    }
}
