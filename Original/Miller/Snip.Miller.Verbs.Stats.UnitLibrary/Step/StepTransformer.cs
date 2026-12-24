using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Values;

namespace Snip.Miller.Verbs.Stats.Step;

/// <summary>
/// mlr 6.24.0's <c>step</c>: adds fields computed from earlier (and, for <c>shift_lead</c> and
/// <c>slwin</c>, later) records of the same group. Records lacking a group-by field pass straight
/// through; with steppers that look forward, each group's records come out that many records late,
/// and the rest at end of stream in arrival order.
/// </summary>
/// <param name="settings">What the flags asked for.</param>
internal sealed class StepTransformer(StepSettings settings) : IRecordTransformer
{
    private static readonly Dictionary<string, Func<StepperSpec, string, StepSettings, IStepper>> Makers = new(StringComparer.Ordinal)
    {
        ["delta"] = (spec, field, _) => new PreviousValueStepper(field, field + "_" + spec.Name, spec.Count, ratio: false),
        ["ratio"] = (spec, field, _) => new PreviousValueStepper(field, field + "_" + spec.Name, spec.Count, ratio: true),
        ["shift"] = (spec, field, _) => new ShiftLagStepper(field, field + "_" + spec.Name, spec.Count),
        ["shift_lag"] = (spec, field, _) => new ShiftLagStepper(field, field + "_" + spec.Name, spec.Count),
        ["shift_lead"] = (spec, field, _) => new ShiftLeadStepper(field, field + "_" + spec.Name, spec.NumberForward),
        ["rsum"] = (_, field, _) => new RunningStepper(field, field + "_rsum", RunningTotal.Sum),
        ["rprod"] = (_, field, _) => new RunningStepper(field, field + "_rprod", RunningTotal.Product),
        ["counter"] = (_, field, _) => new RunningStepper(field, field + "_counter", RunningTotal.Counter),
        ["from-first"] = (_, field, _) => new FromFirstStepper(field),
        ["ewma"] = (_, field, settings) => new EwmaStepper(field, settings.AlphaTexts, settings.EwmaSuffixes),
        ["slwin"] = (spec, field, _) => new SlidingAverageStepper(field, spec.NumberBackward, spec.NumberForward),
    };

    private readonly int numberBackward = settings.Steppers.Max(spec => spec.NumberBackward);
    private readonly int numberForward = settings.Steppers.Max(spec => spec.NumberForward);
    private readonly Dictionary<string, StepGroup> groups = new(StringComparer.Ordinal);
    private readonly LinkedList<PendingRecord> pending = new();
    private readonly Dictionary<MillerMap, LinkedListNode<PendingRecord>> pendingByRecord = new(ReferenceEqualityComparer.Instance);

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        if (!RecordSelection.TrySelect(record, settings.GroupByFieldNames, out string groupingKey, out _))
        {
            sink.Emit(record);
            return;
        }

        if (!this.groups.TryGetValue(groupingKey, out StepGroup? group))
        {
            group = new StepGroup(new RecordWindow(this.numberBackward, this.numberForward));
            this.groups.Add(groupingKey, group);
        }

        group.Window.Ingest(record);
        this.pendingByRecord.Add(record, this.pending.AddLast(new PendingRecord(record, context, group)));
        this.Step(record, group, allocate: true);

        MillerMap? current = group.Window.Get(0);
        if (current is not null)
        {
            this.pendingByRecord.Remove(current, out LinkedListNode<PendingRecord>? node);
            this.pending.Remove(node!);
            sink.Emit(current, node!.Value.Context);
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        foreach ((MillerMap record, _, StepGroup group) in this.pending)
        {
            group.Window.Ingest(null);
            this.Step(record, group, allocate: false);
            MillerMap? current = group.Window.Get(0);
            if (current is not null)
            {
                // Not always the record of this turn: a group with fewer records than the steppers look forward comes out later.
                sink.Emit(current, this.pendingByRecord[current].Value.Context);
            }
        }
    }

    private void Step(MillerMap record, StepGroup group, bool allocate)
    {
        foreach (string valueFieldName in settings.ValueFieldNames)
        {
            if (!record.Contains(valueFieldName))
            {
                group.ClearPrevious(valueFieldName, settings.Steppers.Select(spec => spec.Name));
                continue;
            }

            foreach (StepperSpec spec in settings.Steppers)
            {
                IStepper stepper = allocate
                    ? group.GetOrAdd(valueFieldName, spec.Name, () => this.Allocate(spec, valueFieldName))
                    : group.Get(valueFieldName, spec.Name);
                stepper.Process(group.Window);
            }
        }
    }

    private IStepper Allocate(StepperSpec spec, string valueFieldName) =>
        Makers[spec.Kind](spec, valueFieldName, settings);

    /// <summary>A record whose later records have not all come yet.</summary>
    /// <param name="Record">The record.</param>
    /// <param name="Context">The context it was read with, which it is emitted with (ADR-0240).</param>
    /// <param name="Group">Its group.</param>
    private readonly record struct PendingRecord(MillerMap Record, RecordContext Context, StepGroup Group);
}
