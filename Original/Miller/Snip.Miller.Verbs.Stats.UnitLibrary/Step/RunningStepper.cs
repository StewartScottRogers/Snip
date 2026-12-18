using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Values;

namespace Snip.Miller.Verbs.Stats.Step;

/// <summary>
/// step's <c>rsum</c>, <c>rprod</c> and <c>counter</c>: a running sum, product or count of the
/// field's values in Miller's arithmetic. An empty value gives empty and leaves the total alone.
/// </summary>
/// <param name="inputFieldName">The field stepped.</param>
/// <param name="outputFieldName">The output field.</param>
/// <param name="kind">Which running total.</param>
internal sealed class RunningStepper(string inputFieldName, string outputFieldName, RunningTotal kind) : IStepper
{
    private MillerValue total = MillerValue.FromInt(kind == RunningTotal.Product ? 1 : 0);

    /// <inheritdoc/>
    public void Process(RecordWindow window)
    {
        MillerMap? record = window.Get(0);
        if (record is null || !record.Contains(inputFieldName))
        {
            return;
        }

        MillerValue value = record.Get(inputFieldName);
        if (value.Kind == MillerValueKind.Empty)
        {
            record.Put(outputFieldName, MillerValue.Empty);
            return;
        }

        this.total = kind switch
        {
            RunningTotal.Sum => MillerArithmetic.Plus(value, this.total),
            RunningTotal.Product => MillerArithmetic.Times(value, this.total),
            _ => MillerArithmetic.Plus(this.total, MillerValue.FromInt(1)),
        };
        record.Put(outputFieldName, this.total);
    }

    /// <inheritdoc/>
    public void ClearPrevious()
    {
    }
}
