using System.Numerics;
using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Types.ParseDateTime.Calendar;

/// <summary>
/// parsedatetime 2.6's quantities and units in <c>Calendar</c> (<c>__init__.py</c>):
/// <c>_convertUnitAsWords</c> (lines 296-323), <c>_buildTime</c> (324-392), <c>_quantityToReal</c>
/// (737-760), <c>_evalUnits</c> and <c>_evalQUnits</c> (1067-1102), <c>_UnitsTrapped</c> (1262-1282)
/// and the unit partial parses <c>_partialParseUnits</c> and <c>_partialParseQUnits</c> (1319-1411).
/// </summary>
public sealed partial class ParseDateTimeCalendar
{
    /// <summary>The seconds in one of each <c>timedelta</c> keyword <c>_buildTime</c> passes (line 384).</summary>
    private static readonly Dictionary<string, double> SecondsPerTimedeltaUnit = new(StringComparer.Ordinal)
    {
        ["days"] = 86400,
        ["hours"] = 3600,
        ["minutes"] = 60,
        ["seconds"] = 1,
        ["weeks"] = 604800,
    };

    /// <summary><c>_convertUnitAsWords</c> line 306: <c>re.split(r"[,\s-]+", unitText)</c>.</summary>
    private static readonly Regex UnitWordSeparator = new(@"[,\s-]+", RegexOptions.CultureInvariant);

    /// <summary>
    /// <c>_convertUnitAsWords(unitText)</c>: a number in words, such as <c>two hundred and five</c>,
    /// split at commas, whitespace and hyphens. A <c>small</c> word adds, <c>hundred</c> multiplies,
    /// a <c>magnitude</c> word closes a group, an <c>ignore</c> word is skipped.
    /// </summary>
    /// <param name="unitText">The number text.</param>
    /// <returns>Its value.</returns>
    /// <exception cref="PythonException">An <c>Exception('Unknown number: ' + word)</c> for any other word.</exception>
    public BigInteger ConvertUnitAsWords(string unitText)
    {
        BigInteger a = 0;
        BigInteger b = 0;
        foreach (string word in UnitWordSeparator.Split(unitText))
        {
            if (Ptc.Locale.Small.TryGetValue(word, out int x))
            {
                a += x;
            }
            else if (word == "hundred")
            {
                a *= 100;
            }
            else if (Ptc.Locale.Magnitude.TryGetValue(word, out BigInteger magnitude))
            {
                b += a * magnitude;
                a = 0;
            }
            else if (!Ptc.Locale.Ignore.Contains(word))
            {
                throw new PythonException("Exception", "Unknown number: " + word);
            }
        }

        return a + b;
    }

    /// <summary>
    /// <c>_buildTime(source, quantity, modifier, units)</c>: the source moved by the quantity of the
    /// units, a known modifier multiplying the quantity (and defaulting the units to <c>dy</c>). Years
    /// and months move by <see cref="Inc"/>, days to weeks by a <c>timedelta</c>; an
    /// <c>OverflowError</c> leaves the source as it was and adds no accuracy, otherwise the real unit's
    /// accuracy is added to the open context, raising <c>KeyError</c> for a unit it does not know.
    /// </summary>
    /// <param name="source">The base time, or <see langword="null"/> for <c>time.localtime()</c>.</param>
    /// <param name="quantity">The quantity text, or <see langword="null"/>.</param>
    /// <param name="modifier">The modifier, or <see langword="null"/>.</param>
    /// <param name="units">The unit text, such as <c>days</c> or <c>d</c>, or <see langword="null"/>.</param>
    /// <returns>The moved time's <c>timetuple()</c>.</returns>
    /// <exception cref="PythonException">
    /// A <c>RuntimeError</c> outside a context, <c>ValueError</c> for a source <c>datetime</c> rejects or a
    /// NaN quantity, <c>KeyError</c> for an unknown unit.
    /// </exception>
    public PythonStructTime BuildTime(PythonStructTime? source, string? quantity, string? modifier, string? units)
    {
        ParseDateTimeContext context = CurrentContext;
        PythonStructTime src = source ?? PythonStructTime.LocalTime(Ptc.TimeProvider);
        double qty = QuantityToReal(quantity is null ? string.Empty : PythonStrings.Strip(quantity));
        if (modifier is not null && Ptc.Locale.Modifiers.TryGetValue(modifier, out int factor))
        {
            qty *= factor;
            units = string.IsNullOrEmpty(units) ? "dy" : units;
        }

        DateTime start = NewPythonDateTime(src.Year, src.Month, src.Day, src.Hour, src.Minute, src.Second);
        string realUnit = RealUnitOf(units);
        DateTime target;
        try
        {
            target = MoveByUnit(start, realUnit, qty);
        }
        catch (PythonException error) when (error.TypeName == "OverflowError")
        {
            return TimeTuple(start);
        }

        context.UpdateAccuracy(realUnit);
        return TimeTuple(target);
    }

    /// <summary>
    /// <c>_quantityToReal(quantity)</c>: an empty quantity is 1.0; else <c>float()</c> of it with commas
    /// read as points, else its <c>numbers</c> word's value, else 0.0.
    /// </summary>
    /// <param name="quantity">The quantity text.</param>
    /// <returns>The quantity as a float.</returns>
    public double QuantityToReal(string quantity)
    {
        if (quantity.Length == 0)
        {
            return 1.0;
        }

        try
        {
            return PythonFloat.Parse(quantity.Replace(',', '.'));
        }
        catch (PythonException)
        {
            return Ptc.Locale.Numbers.TryGetValue(quantity, out int number) ? number : 0.0;
        }
    }

    /// <summary>
    /// <c>_evalUnits(datetimeString, sourceTime)</c>: <see cref="EvalDT"/> on the text, then
    /// <see cref="BuildTime"/> with the <c>CRE_UNITS</c> match's units and the text before them as
    /// the quantity. <see cref="PartialParseUnits"/> passes only text <c>CRE_UNITS</c> matched, so the
    /// <c>UnboundLocalError</c> Python would raise for text without units cannot arise from it; a
    /// direct call with such text raises it.
    /// </summary>
    /// <param name="datetimeString">The quantity and units, such as <c>5 minutes</c>.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/>.</param>
    /// <returns>The moved time.</returns>
    /// <exception cref="PythonException">A <c>RuntimeError</c> outside a context, or what <see cref="BuildTime"/> raises.</exception>
    public PythonStructTime EvalUnits(string datetimeString, PythonStructTime? sourceTime) =>
        EvalQuantity(datetimeString, sourceTime, "CRE_UNITS", "units");

    /// <summary>
    /// <c>_evalQUnits(datetimeString, sourceTime)</c>: <see cref="EvalUnits"/> with <c>CRE_QUNITS</c>'s
    /// one-letter units, such as <c>5h</c>.
    /// </summary>
    /// <param name="datetimeString">The quantity and unit letter.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/>.</param>
    /// <returns>The moved time.</returns>
    /// <exception cref="PythonException">A <c>RuntimeError</c> outside a context, or what <see cref="BuildTime"/> raises.</exception>
    public PythonStructTime EvalQUnits(string datetimeString, PythonStructTime? sourceTime) =>
        EvalQuantity(datetimeString, sourceTime, "CRE_QUNITS", "qunits");

    /// <summary>
    /// <c>_UnitsTrapped(s, m, key)</c>: whether the units match <paramref name="m"/> is really a day with
    /// its suffix, such as <c>1st</c>: <c>CRE_DAY2</c>'s first match in <paramref name="s"/> starts its
    /// suffix where the units start, its day where the quantity starts, and the quantity is the day
    /// followed by the units.
    /// </summary>
    /// <param name="s">The text searched.</param>
    /// <param name="m">The <c>CRE_UNITS</c> or <c>CRE_QUNITS</c> match.</param>
    /// <param name="key">The units group, <c>units</c> or <c>qunits</c>.</param>
    /// <returns>Whether the match is a trapped day suffix.</returns>
    public bool UnitsTrapped(string s, Match m, string key)
    {
        Match m2 = Ptc.Compiled("CRE_DAY2").Match(s);
        if (!m2.Success)
        {
            return false;
        }

        string t = m2.Groups["day"].Value + m.Groups[key].Value;
        return GroupStart(m.Groups[key]) == GroupStart(m2.Groups["suffix"])
            && m.Groups["qty"].Index == m2.Groups["day"].Index
            && m.Groups["qty"].Value == t;
    }

    /// <summary>
    /// <c>_partialParseUnits(s, sourceTime)</c>: the first <c>CRE_UNITS</c> match, unless
    /// <see cref="UnitsTrapped"/>, evaluated by <see cref="EvalUnits"/>. A quantity that is not the whole
    /// text leaves <c>'%s %s' % (chunk1, chunk2)</c>, a <c>-</c> ending the text before it moving onto
    /// the quantity; the whole text leaves <c>''</c>.
    /// </summary>
    /// <param name="s">The date and time text.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/>.</param>
    /// <returns>The remaining text, the source time and whether units were found.</returns>
    /// <exception cref="PythonException">A <c>RuntimeError</c> outside a context, or what <see cref="BuildTime"/> raises.</exception>
    public (string Remaining, PythonStructTime? SourceTime, bool Matched) PartialParseUnits(string s, PythonStructTime? sourceTime) =>
        PartialParseQuantity(s, sourceTime, "CRE_UNITS", "units", EvalUnits);

    /// <summary>
    /// <c>_partialParseQUnits(s, sourceTime)</c>: <see cref="PartialParseUnits"/> with <c>CRE_QUNITS</c>
    /// and <see cref="EvalQUnits"/>.
    /// </summary>
    /// <param name="s">The date and time text.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/>.</param>
    /// <returns>The remaining text, the source time and whether units were found.</returns>
    /// <exception cref="PythonException">A <c>RuntimeError</c> outside a context, or what <see cref="BuildTime"/> raises.</exception>
    public (string Remaining, PythonStructTime? SourceTime, bool Matched) PartialParseQUnits(string s, PythonStructTime? sourceTime) =>
        PartialParseQuantity(s, sourceTime, "CRE_QUNITS", "qunits", EvalQUnits);

    /// <summary><c>_evalUnits</c> and <c>_evalQUnits</c>: the units and the quantity before them, passed to <see cref="BuildTime"/>.</summary>
    private PythonStructTime EvalQuantity(string datetimeString, PythonStructTime? sourceTime, string creName, string key)
    {
        string s = PythonStrings.Strip(datetimeString);
        sourceTime = EvalDT(datetimeString, sourceTime);
        Match m = Ptc.Compiled(creName).Match(s);
        if (!m.Success)
        {
            throw new PythonException("UnboundLocalError", "cannot access local variable 'units' where it is not associated with a value");
        }

        Group units = m.Groups[key];
        return BuildTime(sourceTime, s[..units.Index], string.Empty, units.Value);
    }

    /// <summary><c>_partialParseUnits</c> and <c>_partialParseQUnits</c> (lines 1319-1411).</summary>
    private (string Remaining, PythonStructTime? SourceTime, bool Matched) PartialParseQuantity(
        string s, PythonStructTime? sourceTime, string creName, string key, Func<string, PythonStructTime?, PythonStructTime> evaluate)
    {
        Match m = Ptc.Compiled(creName).Match(s);
        if (!m.Success || UnitsTrapped(s, m, key))
        {
            return (s, sourceTime, false);
        }

        Group qty = m.Groups["qty"];
        if (qty.Value == s)
        {
            return (string.Empty, evaluate(s, sourceTime), true);
        }

        string parseStr = qty.Value;
        string chunk1 = PythonStrings.Strip(s[..qty.Index]);
        string chunk2 = PythonStrings.Strip(s[(qty.Index + qty.Length)..]);
        if (chunk1.EndsWith('-'))
        {
            parseStr = "-" + parseStr;
            chunk1 = chunk1[..^1];
        }

        return ($"{chunk1} {chunk2}", evaluate(parseStr, sourceTime), true);
    }

    /// <summary>
    /// <c>_buildTime</c> lines 366-370: the <c>units</c> key whose spellings hold the unit, else the
    /// unit itself; None, which no accuracy name matches, raises <c>KeyError: None</c> at line 390.
    /// </summary>
    private string RealUnitOf(string? units)
    {
        if (units is null)
        {
            throw new PythonException("KeyError", "None");
        }

        foreach ((string key, IReadOnlyList<string> values) in Ptc.Locale.Units)
        {
            if (values.Contains(units))
            {
                return key;
            }
        }

        return units;
    }

    /// <summary><c>_buildTime</c> lines 381-385: <see cref="Inc"/> for years and months, a <c>timedelta</c> for days to weeks.</summary>
    private DateTime MoveByUnit(DateTime start, string realUnit, double qty) => realUnit switch
    {
        "years" => Inc(start, year: qty),
        "months" => Inc(start, month: qty),
        _ when SecondsPerTimedeltaUnit.TryGetValue(realUnit, out double seconds) => AddTimedeltaSeconds(start, qty * seconds),
        _ => start,
    };

    /// <summary>
    /// <c>start + datetime.timedelta(seconds=seconds)</c>: the seconds rounded half to even to the
    /// microsecond, <c>ValueError</c> for NaN, <c>OverflowError</c> for an infinity, a delta past
    /// <c>timedelta.max</c> or a result past the calendar.
    /// </summary>
    private static DateTime AddTimedeltaSeconds(DateTime start, double seconds)
    {
        double microseconds = Math.Round(seconds * 1_000_000.0, MidpointRounding.ToEven);
        if (double.IsNaN(microseconds))
        {
            throw new PythonException("ValueError", "cannot convert float NaN to integer");
        }

        if (Math.Abs(microseconds) > 86_400_000_000.0 * 999_999_999.0)
        {
            throw new PythonException("OverflowError", double.IsInfinity(microseconds)
                ? "cannot convert float infinity to integer"
                : "days=" + new BigInteger(Math.Floor(microseconds / 86_400_000_000.0)) + "; must have magnitude <= 999999999");
        }

        double ticks = start.Ticks + (microseconds * TimeSpan.TicksPerMicrosecond);
        return ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks
            ? throw new PythonException("OverflowError", "date value out of range")
            : start.AddTicks((long)microseconds * TimeSpan.TicksPerMicrosecond);
    }

    /// <summary><c>m.start(group)</c>: the group's index, or -1 when it did not take part in the match.</summary>
    private static int GroupStart(Group group) => group.Success ? group.Index : -1;
}
