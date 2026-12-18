using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Values;

namespace Snip.Miller.Verbs.Stats.Step;

/// <summary>
/// step's <c>delta_n</c> and <c>ratio_n</c>: the current value minus (or divided by) the value
/// <c>n</c> records back, 0 (or 1) until there is one. An empty value gives empty and forgets.
/// </summary>
/// <param name="inputFieldName">The field stepped.</param>
/// <param name="outputFieldName">The output field, <c>{field}_{stepper}</c>.</param>
/// <param name="count">How many records back.</param>
/// <param name="ratio">Whether this is <c>ratio</c> rather than <c>delta</c>.</param>
internal sealed class PreviousValueStepper(string inputFieldName, string outputFieldName, long count, bool ratio) : IStepper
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

        if (!record.Contains(inputFieldName))
        {
            this.ClearPrevious();
            return;
        }

        MillerValue value = record.Get(inputFieldName);
        if (value.Kind == MillerValueKind.Empty)
        {
            this.ClearPrevious();
            record.Put(outputFieldName, MillerValue.Empty);
            return;
        }

        record.Put(outputFieldName, this.Step(value));
    }

    // The delta or ratio against the value n back: 0 or 1 until there is one.
    private MillerValue Step(MillerValue value)
    {
        bool hasPrevious = this.previous.Push(value, out MillerValue? before);
        if (!hasPrevious || before is null)
        {
            return ratio ? MillerValue.FromInt(1) : MillerValue.FromInt(0);
        }

        return ratio ? MillerArithmetic.Divide(value, before) : MillerArithmetic.Minus(value, before);
    }

    /// <inheritdoc/>
    public void ClearPrevious() => this.previous.Push(null, out _);
}
