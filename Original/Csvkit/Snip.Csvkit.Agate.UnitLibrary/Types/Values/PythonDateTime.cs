using System.Globalization;

namespace Snip.Csvkit.Agate.Types.Values;

/// <summary>
/// Python's <c>datetime.datetime</c> (CPython 3.14 <c>Lib/_pydatetime.py</c>, class <c>datetime</c>):
/// naive, or aware with a fixed UTC offset (<c>datetime.timezone</c>). Like Python it holds whole
/// microseconds; ticks below a microsecond are dropped.
/// </summary>
public sealed class PythonDateTime
{
    /// <summary>Creates the date and time, naive when <paramref name="utcOffset"/> is <see langword="null"/>.</summary>
    /// <param name="value">The local date and time; its <see cref="DateTime.Kind"/> is ignored.</param>
    /// <param name="utcOffset">The fixed UTC offset, strictly within one day, or <see langword="null"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">The offset is a day or more, as Python's <c>timezone</c> refuses.</exception>
    public PythonDateTime(DateTime value, TimeSpan? utcOffset)
    {
        if (utcOffset is TimeSpan offset && offset.Duration() >= TimeSpan.FromDays(1))
        {
            throw new ArgumentOutOfRangeException(nameof(utcOffset), "offset must be a timedelta strictly between -timedelta(hours=24) and timedelta(hours=24).");
        }

        Value = new DateTime(value.Ticks - (value.Ticks % TicksPerMicrosecond), DateTimeKind.Unspecified);
        UtcOffset = utcOffset is TimeSpan kept ? new TimeSpan(kept.Ticks - (kept.Ticks % TicksPerMicrosecond)) : null;
    }

    private const long TicksPerMicrosecond = TimeSpan.TicksPerMillisecond / 1000;

    /// <summary>Gets the local date and time, in whole microseconds.</summary>
    public DateTime Value { get; }

    /// <summary>Gets the fixed UTC offset, or <see langword="null"/> for a naive datetime.</summary>
    public TimeSpan? UtcOffset { get; }

    /// <summary>
    /// Ports <c>datetime.isoformat(sep)</c> with <c>timespec='auto'</c>: the date, the separator,
    /// <c>HH:MM:SS</c>, <c>.ffffff</c> when there are microseconds, then the offset as
    /// <c>_format_offset</c> writes it.
    /// </summary>
    /// <param name="separator">The character between date and time.</param>
    /// <returns>The ISO 8601 text.</returns>
    public string IsoFormat(char separator = 'T') =>
        PythonDate.Format(DateOnly.FromDateTime(Value)) + separator + FormatTime() + FormatOffset();

    /// <summary>Ports <c>datetime.__str__</c>, which is <c>isoformat(sep=' ')</c>.</summary>
    /// <returns>The date and time separated by a space.</returns>
    public override string ToString() => IsoFormat(' ');

    private string FormatTime()
    {
        int microseconds = (int)(Value.Ticks % TimeSpan.TicksPerSecond / TicksPerMicrosecond);
        string time = string.Create(CultureInfo.InvariantCulture, $"{Value.Hour:D2}:{Value.Minute:D2}:{Value.Second:D2}");
        return microseconds == 0 ? time : time + string.Create(CultureInfo.InvariantCulture, $".{microseconds:D6}");
    }

    /// <summary>
    /// Ports <c>_format_offset</c>: a sign, <c>HH:MM</c>, then <c>:SS</c> when there are seconds or
    /// microseconds and <c>.ffffff</c> when there are microseconds.
    /// </summary>
    private string FormatOffset()
    {
        if (UtcOffset is not TimeSpan offset)
        {
            return string.Empty;
        }

        string sign = offset < TimeSpan.Zero ? "-" : "+";
        TimeSpan magnitude = offset.Duration();
        string text = string.Create(CultureInfo.InvariantCulture, $"{sign}{magnitude.Hours:D2}:{magnitude.Minutes:D2}");
        return text + FormatOffsetSeconds(magnitude);
    }

    /// <summary>The <c>if ss or ss.microseconds:</c> part of <c>_format_offset</c>.</summary>
    private static string FormatOffsetSeconds(TimeSpan magnitude)
    {
        int microseconds = (int)(magnitude.Ticks % TimeSpan.TicksPerSecond / TicksPerMicrosecond);
        if (magnitude.Seconds == 0 && microseconds == 0)
        {
            return string.Empty;
        }

        string seconds = string.Create(CultureInfo.InvariantCulture, $":{magnitude.Seconds:D2}");
        return microseconds == 0 ? seconds : seconds + string.Create(CultureInfo.InvariantCulture, $".{microseconds:D6}");
    }
}
