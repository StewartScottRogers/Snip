using System.Text;
using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>implode</c>: an array of code points as a string. Each number is truncated; one outside Unicode's range or
/// a surrogate becomes U+FFFD; anything but a number is an error.
/// </summary>
internal sealed class JqImplodeBuiltin : JqCancellableBuiltin
{
    private const int LastCodePoint = 0x10FFFF;
    private const int FirstSurrogate = 0xD800;
    private const int LastSurrogate = 0xDFFF;

    /// <inheritdoc/>
    public override string Name => "implode";

    /// <inheritdoc/>
    public override int Arity => 0;

    /// <inheritdoc/>
    public override JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments, CancellationToken cancellation)
    {
        if (input is not JqArray array)
        {
            throw new JqError("implode input must be an array");
        }

        StringBuilder text = new();
        foreach (JqValue element in array.Elements)
        {
            cancellation.ThrowIfCancellationRequested();
            text.Append(char.ConvertFromUtf32(CodePoint(element)));
        }

        return new JqString(text.ToString());
    }

    private static int CodePoint(JqValue element)
    {
        if (element is not JqNumber number || double.IsNaN(number.Value))
        {
            throw JqTypeErrors.For(element, "can't be imploded, unicode codepoint needs to be numeric");
        }

        double value = Math.Truncate(number.Value);
        return IsScalarValue(value) ? (int)value : Rune.ReplacementChar.Value;
    }

    private static bool IsScalarValue(double value)
    {
        return value >= 0 && value <= LastCodePoint && (value < FirstSurrogate || value > LastSurrogate);
    }
}
