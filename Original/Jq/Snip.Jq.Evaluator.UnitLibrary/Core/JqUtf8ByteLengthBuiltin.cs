using System.Text;
using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>utf8bytelength</c>: the number of bytes a string takes in UTF-8.
/// </summary>
internal sealed class JqUtf8ByteLengthBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "utf8bytelength";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => input is JqString text
        ? new JqNumber(Encoding.UTF8.GetByteCount(text.Value))
        : throw JqTypeErrors.For(input, "only strings have UTF-8 byte length");
}
