using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Values;

namespace Snip.Miller.Verbs.Stats.Step;

/// <summary>step's <c>from-first</c>: the value minus the first value seen, 0 on the first.</summary>
/// <param name="inputFieldName">The field stepped.</param>
internal sealed class FromFirstStepper(string inputFieldName) : IStepper
{
    private MillerValue? first;

    /// <inheritdoc/>
    public void Process(RecordWindow window)
    {
        MillerMap? record = window.Get(0);
        if (record is null || !record.Contains(inputFieldName))
        {
            return;
        }

        MillerValue value = record.Get(inputFieldName);
        MillerValue fromFirst = MillerValue.FromInt(0);
        if (this.first is null)
        {
            this.first = value;
        }
        else
        {
            fromFirst = MillerArithmetic.Minus(value, this.first);
        }

        record.Put(inputFieldName + "_from_first", fromFirst);
    }

    /// <inheritdoc/>
    public void ClearPrevious()
    {
    }
}
