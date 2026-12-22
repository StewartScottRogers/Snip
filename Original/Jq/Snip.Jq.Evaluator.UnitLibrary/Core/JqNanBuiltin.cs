using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>nan</c>: not-a-number, whatever the input. It is C's <c>NAN</c>, whose sign bit is clear, so
/// <c>copysign(-3; nan)</c> is 3; <see cref="double.NaN"/> has its sign bit set.
/// </summary>
internal sealed class JqNanBuiltin : IJqBuiltin
{
    private const ulong PositiveNanBits = 0x7FF8_0000_0000_0000;

    /// <inheritdoc/>
    public string Name => "nan";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => new JqNumber(BitConverter.UInt64BitsToDouble(PositiveNanBits));
}
