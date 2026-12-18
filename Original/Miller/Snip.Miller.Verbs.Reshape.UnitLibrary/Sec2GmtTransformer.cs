using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>
/// <c>sec2gmt</c>: each named field holding a number of seconds (or milliseconds, microseconds or
/// nanoseconds) since the epoch becomes its ISO 8601 UTC timestamp; any other value is left as is.
/// An int is scaled to nanoseconds exactly, as mlr does, unless that overflows; a float is divided.
/// </summary>
/// <param name="fieldNames">The fields to convert.</param>
/// <param name="unitsPerSecond">1, or 1,000, 1,000,000 or 1,000,000,000 for <c>--millis</c>, <c>--micros</c> and <c>--nanos</c>.</param>
/// <param name="decimalPlaces">The decimal places of seconds to write (<c>-1</c> to <c>-9</c>), 0 by default.</param>
internal sealed class Sec2GmtTransformer(IReadOnlyList<string> fieldNames, long unitsPerSecond, int decimalPlaces) : IRecordTransformer
{
    private readonly long nanosecondsPerUnit = 1_000_000_000 / unitsPerSecond;

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        foreach (string fieldName in fieldNames)
        {
            string? timestamp = this.Timestamp(record.Get(fieldName));
            if (timestamp is not null)
            {
                record.Put(fieldName, MillerValue.FromString(timestamp));
            }
        }

        sink.Emit(record);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }

    private string? Timestamp(MillerValue value)
    {
        if (value.Kind == MillerValueKind.Int && this.TryScaleToNanoseconds(value.IntValue, out long nanoseconds))
        {
            return GmtTimestamp.FromEpochNanoseconds(nanoseconds, decimalPlaces);
        }

        return value.IsNumeric ? GmtTimestamp.FromEpochSeconds(ToFloat(value) / unitsPerSecond, decimalPlaces) : null;
    }

    private bool TryScaleToNanoseconds(long units, out long nanoseconds)
    {
        bool overflows = units > long.MaxValue / this.nanosecondsPerUnit || units < long.MinValue / this.nanosecondsPerUnit;
        nanoseconds = overflows ? 0 : units * this.nanosecondsPerUnit;
        return !overflows;
    }

    private static double ToFloat(MillerValue value) => value.Kind == MillerValueKind.Int ? value.IntValue : value.FloatValue;
}
