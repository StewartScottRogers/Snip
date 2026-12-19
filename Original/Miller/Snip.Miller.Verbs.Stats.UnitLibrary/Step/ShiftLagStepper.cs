using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Step;

/// <summary>step's <c>shift</c> and <c>shift_lag_n</c>: the value <c>n</c> records back, empty until there is one.</summary>
/// <param name="inputFieldName">The field stepped.</param>
/// <param name="outputFieldName">The output field, <c>{field}_{stepper}</c>.</param>
/// <param name="count">How many records back.</param>
internal sealed class ShiftLagStepper(string inputFieldName, string outputFieldName, long count) : IStepper
{
    private readonly ValueRing previous = new(count);

    /// <inheritdoc/>
    public void Process(RecordWindow window)
    {
        MillerMap? record = window.Get(0);
        if (record is null)
        {
            return;
        }

        MillerValue? value = record.Contains(inputFieldName) ? record.Get(inputFieldName) : null;
        bool hasPrevious = this.previous.Push(value, out MillerValue? before);
        record.Put(outputFieldName, hasPrevious && before is not null ? before : MillerValue.Empty);
    }

    /// <inheritdoc/>
    public void ClearPrevious() => this.previous.Push(null, out _);
}
