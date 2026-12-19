using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Values;

namespace Snip.Miller.Verbs.Stats.Stats1;

/// <summary>
/// stats1's <c>min</c>, <c>max</c>, <c>minlen</c> and <c>maxlen</c>: Miller's min or max of the
/// values (numbers before strings), or of their lengths in code points.
/// </summary>
/// <param name="findMaximum">Whether this is <c>max</c> or <c>maxlen</c>.</param>
/// <param name="ofLengths">Whether this is <c>minlen</c> or <c>maxlen</c>.</param>
internal sealed class ExtremeAccumulator(bool findMaximum, bool ofLengths) : IStats1Accumulator
{
    private MillerValue extreme = MillerValue.Absent;

    /// <inheritdoc/>
    public void Ingest(MillerValue value)
    {
        MillerValue candidate = ofLengths ? MillerValue.FromInt(MillerValueText.CodePointLength(MillerValueText.Of(value))) : value;
        this.extreme = findMaximum ? MillerArithmetic.Max(this.extreme, candidate) : MillerArithmetic.Min(this.extreme, candidate);
    }

    /// <inheritdoc/>
    public MillerValue Emit() => this.extreme.Kind == MillerValueKind.Absent ? MillerValue.Empty : this.extreme;

    /// <inheritdoc/>
    public void Reset() => this.extreme = MillerValue.Absent;
}
