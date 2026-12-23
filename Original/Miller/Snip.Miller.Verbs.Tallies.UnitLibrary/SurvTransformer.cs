namespace Snip.Miller.Verbs.Tallies;

/// <summary>
/// Takes each record's duration and status and, at the end, emits the survival curve as records of <c>time</c> and
/// <c>survival</c>. A record without either field is dropped.
/// </summary>
/// <param name="durationFieldName">The field that holds the time of the event or censoring.</param>
/// <param name="statusFieldName">The field that holds 0 for a censored subject and any other number for an event.</param>
/// <param name="reader">Refuses values that are not numbers.</param>
internal sealed class SurvTransformer(string durationFieldName, string statusFieldName, TallyValueReader reader) : IRecordTransformer
{
    private readonly List<(double Time, bool IsEvent)> observations = [];

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        if (!record.Contains(durationFieldName))
        {
            return;
        }

        double duration = reader.NumberOf(record.Get(durationFieldName));
        if (!record.Contains(statusFieldName))
        {
            return;
        }

        bool isEvent = reader.NumberOf(record.Get(statusFieldName)) != 0;

        // The library mlr calls finds its columns by name, so one field given as both is read as the status, 1 or 0, twice.
        double status = isEvent ? 1 : 0;
        this.observations.Add((durationFieldName == statusFieldName ? status : duration, isEvent));
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        foreach ((double time, double survival) in SurvivalCurve.Estimate(this.observations))
        {
            MillerMap point = new();
            point.Put("time", MillerValue.FromFloat(time));
            point.Put("survival", MillerValue.FromFloat(survival));
            sink.Emit(point);
        }
    }
}
