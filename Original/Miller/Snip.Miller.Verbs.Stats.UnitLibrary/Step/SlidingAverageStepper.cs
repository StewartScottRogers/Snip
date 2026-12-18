using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Values;

namespace Snip.Miller.Verbs.Stats.Step;

/// <summary>
/// step's <c>slwin_m_n</c>: the average of the field's non-empty values from <c>m</c> records back
/// to <c>n</c> forward, as <c>{field}_{m}_{n}</c>; empty where there are none.
/// </summary>
/// <param name="inputFieldName">The field stepped.</param>
/// <param name="numberBackward">How many records back.</param>
/// <param name="numberForward">How many records forward.</param>
internal sealed class SlidingAverageStepper(string inputFieldName, int numberBackward, int numberForward) : IStepper
{
    /// <inheritdoc/>
    public void Process(RecordWindow window)
    {
        long count = 0;
        MillerValue sum = MillerValue.FromFloat(0.0);
        for (int offset = -numberBackward; offset <= numberForward; offset++)
        {
            MillerValue value = this.ValueAt(window, offset);
            if (value.Kind is not (MillerValueKind.Absent or MillerValueKind.Empty))
            {
                sum = MillerArithmetic.Plus(sum, value);
                count++;
            }
        }

        MillerMap? record = window.Get(0);
        if (record is null)
        {
            return;
        }

        string outputFieldName = $"{inputFieldName}_{numberBackward}_{numberForward}";
        record.Put(outputFieldName, count == 0 ? MillerValue.Empty : MillerArithmetic.Divide(sum, MillerValue.FromInt(count)));
    }

    private MillerValue ValueAt(RecordWindow window, int offset) => window.Get(offset)?.Get(inputFieldName) ?? MillerValue.Absent;

    /// <inheritdoc/>
    public void ClearPrevious()
    {
    }
}
