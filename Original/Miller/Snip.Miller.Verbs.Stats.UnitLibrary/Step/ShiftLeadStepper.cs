using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Step;

/// <summary>step's <c>shift_lead_n</c>: the value <c>n</c> records forward, empty where there is none.</summary>
/// <param name="inputFieldName">The field stepped.</param>
/// <param name="outputFieldName">The output field, <c>{field}_{stepper}</c>.</param>
/// <param name="count">How many records forward.</param>
internal sealed class ShiftLeadStepper(string inputFieldName, string outputFieldName, int count) : IStepper
{
    /// <inheritdoc/>
    public void Process(RecordWindow window)
    {
        MillerMap? record = window.Get(0);
        if (record is null)
        {
            return;
        }

        MillerMap? next = window.Get(count);
        if (next is null)
        {
            record.Put(outputFieldName, MillerValue.Empty);
        }
        else if (next.Contains(inputFieldName))
        {
            record.Put(outputFieldName, next.Get(inputFieldName));
        }
    }

    /// <inheritdoc/>
    public void ClearPrevious()
    {
    }
}
