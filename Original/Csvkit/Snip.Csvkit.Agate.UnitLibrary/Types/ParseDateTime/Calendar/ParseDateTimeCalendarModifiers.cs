using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Types.ParseDateTime.Calendar;

/// <summary>
/// parsedatetime 2.6's modifiers in <c>Calendar</c> (<c>__init__.py</c>): <c>_evalModifier</c>
/// (lines 761-1015) and <c>_partialParseModifier</c> (1283-1317).
/// </summary>
public sealed partial class ParseDateTimeCalendar
{
    /// <summary><c>_evalModifier</c> line 917: the modifiers that move a weekday relative to this week.</summary>
    private static readonly string[] WeekRelativeModifiers = ["this", "next", "last", "prior", "previous"];

    /// <summary><c>_evalModifier</c> lines 811-875: the <c>units</c> keys tried in turn.</summary>
    private static readonly string[] ModifierUnitKeys = ["months", "weeks", "days", "hours", "years"];

    /// <summary>
    /// Gets or sets <c>self.parse(s, sourceTime, VERSION_CONTEXT_STYLE)</c> as <c>_evalModifier</c> calls
    /// it: the value and the sub-parse's context. It is <see cref="Parse"/> (ADR-0118) unless a test
    /// sets its own.
    /// </summary>
    internal Func<string, PythonStructTime?, (PythonStructTime Value, ParseDateTimeContext Context)> NestedParse
    {
        get => nestedParse ?? Parse;
        set => nestedParse = value;
    }

    /// <summary>A test's own <see cref="NestedParse"/>, or <see langword="null"/> for <see cref="Parse"/>.</summary>
    private Func<string, PythonStructTime?, (PythonStructTime Value, ParseDateTimeContext Context)>? nestedParse;

    /// <summary>
    /// <c>_evalModifier(modifier, chunk1, chunk2, sourceTime)</c>: applies the modifier (<c>next</c>,
    /// <c>last</c>, <c>end of</c>, <c>ago</c> and the rest) to the unit that follows it, the first word
    /// of <paramref name="chunk2"/>: a month, week, day, hour or year unit, a weekday or a
    /// <c>CRE_TIME</c> word; <c>eom</c> and <c>eoy</c> end the month or year; any other text is parsed
    /// and the modifier applied to a number in <paramref name="chunk1"/>. Adds the accuracy found to
    /// the open context. A missing <paramref name="sourceTime"/> is read as <c>time.localtime()</c>
    /// but stays <see langword="null"/> where no branch replaces it. The start time is
    /// <c>StartHour</c>:00:00; lines 787-794's <c>StartTimeFromSourceTime</c> branch is left out, as
    /// agate's <c>Constants</c> keeps it false.
    /// </summary>
    /// <param name="modifier">A <c>Modifiers</c> key.</param>
    /// <param name="chunk1">The text before the modifier.</param>
    /// <param name="chunk2">The text after the modifier.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/>.</param>
    /// <returns><c>'%s %s' % (chunk1, chunk2)</c> of what is left, and the source time.</returns>
    /// <exception cref="PythonException">
    /// <c>KeyError</c> for an unknown modifier or weekday spelling, <c>RuntimeError</c> outside a
    /// context, <c>ValueError</c> or <c>OverflowError</c> for a date <c>datetime</c> rejects, the
    /// <c>TypeError</c>s noted on the branches, and what the nested parse raises.
    /// </exception>
    public (string Remaining, PythonStructTime? SourceTime) EvalModifier(string modifier, string chunk1, string chunk2, PythonStructTime? sourceTime)
    {
        if (!Ptc.Locale.Modifiers.TryGetValue(modifier, out int offset))
        {
            throw new PythonException("KeyError", PythonText.Repr(modifier));
        }

        PythonStructTime now = sourceTime ?? PythonStructTime.LocalTime(Ptc.TimeProvider);
        ModifierState state = new(CurrentContext, modifier, offset, now, chunk1, sourceTime) { StartHour = Ptc.StartHour };
        Match m = Ptc.Compiled("CRE_REMAINING").Match(chunk2);
        (state.Unit, state.Chunk2) = m.Success ? (chunk2[..m.Index], chunk2[(m.Index + 1)..]) : (chunk2, string.Empty);
        if (!TryEvalModifierUnit(state))
        {
            EvalModifierOther(state);
        }

        return ($"{state.Chunk1} {state.Chunk2}", state.SourceTime);
    }

    /// <summary>
    /// <c>_partialParseModifier(s, sourceTime)</c>: the first <c>CRE_MODIFIER</c> match, evaluated by
    /// <see cref="EvalModifier"/> with the stripped text before and after it (or with none when the
    /// modifier is the whole text).
    /// </summary>
    /// <param name="s">The date and time text.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/>.</param>
    /// <returns>The remaining text, the source time and whether a modifier was found.</returns>
    /// <exception cref="PythonException">What <see cref="EvalModifier"/> raises.</exception>
    public (string Remaining, PythonStructTime? SourceTime, bool Matched) PartialParseModifier(string s, PythonStructTime? sourceTime)
    {
        Match m = Ptc.Compiled("CRE_MODIFIER").Match(s);
        if (!m.Success)
        {
            return (s, sourceTime, false);
        }

        (string remaining, PythonStructTime? time) = m.Value != s
            ? EvalModifier(m.Value, PythonStrings.Strip(s[..m.Index]), PythonStrings.Strip(s[(m.Index + m.Length)..]), sourceTime)
            : EvalModifier(s, string.Empty, string.Empty, sourceTime);
        return (remaining, time, true);
    }

    /// <summary><c>_evalModifier</c> lines 811-883: a month, week, day, hour or year unit after the modifier.</summary>
    private bool TryEvalModifierUnit(ModifierState state)
    {
        string? key = ModifierUnitKeys.FirstOrDefault(unitKey => Ptc.Locale.Units[unitKey].Contains(state.Unit));
        switch (key)
        {
            case "months":
                EvalModifierMonths(state);
                break;
            case "weeks":
                EvalModifierWeeks(state);
                break;
            case "days":
                EvalModifierDays(state);
                break;
            case "hours":
                EvalModifierHours(state);
                break;
            case "years":
                EvalModifierYears(state);
                break;
            default:
                return false;
        }

        return true;
    }

    /// <summary><c>_evalModifier</c> lines 885-1010: <c>eom</c>, <c>eoy</c>, a weekday, a <c>CRE_TIME</c> word, or other text.</summary>
    private void EvalModifierOther(ModifierState state)
    {
        if (state.Modifier is "eom" or "eoy")
        {
            EvalModifierEndOfMonthOrYear(state);
            return;
        }

        Match? weekday = MatchesAtStart("CRE_WEEKDAY", state.Unit);
        if (weekday is not null)
        {
            EvalModifierWeekday(state, weekday.Value);
        }
        else if (IsLoneTimeWord(state))
        {
            PythonStructTime t = NestedParse(state.Unit, null).Value;
            DateTime start = NewPythonDateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute, t.Second);
            state.SourceTime = TimeTuple(AddPythonDays(start, state.Offset));
        }
        else
        {
            EvalModifierText(state);
        }
    }

    /// <summary><c>_evalModifier</c> line 942: no text before or after, and the unit is a <c>CRE_TIME</c> word.</summary>
    private bool IsLoneTimeWord(ModifierState state) =>
        state.Chunk1.Length == 0 && state.Chunk2.Length == 0 && MatchesAtStart("CRE_TIME", state.Unit) is not null;

    /// <summary><c>_evalModifier</c> lines 885-896: <c>eom</c> is this month's last day, <c>eoy</c> 31 December, at the start time.</summary>
    private void EvalModifierEndOfMonthOrYear(ModifierState state)
    {
        PythonStructTime now = state.Now;
        bool endOfYear = state.Modifier == "eoy";
        int month = endOfYear ? 12 : now.Month;
        state.SourceTime = state.StartOf(now with { Month = month, Day = Ptc.DaysInMonth(month, now.Year) ?? throw NoneAsInteger() });
        state.Context.UpdateAccuracy(endOfYear ? ParseDateTimeContext.AccuracyMonth : ParseDateTimeContext.AccuracyDay);
    }

    /// <summary>
    /// <c>_evalModifier</c> lines 811-832: <c>end of</c> the month (a month's last day, a <c>TypeError</c>
    /// for a source month outside 1 to 12, whose None the tuple cannot hold), the same day next month
    /// for offset 2, or the first of the month <c>offset</c> months on.
    /// </summary>
    private void EvalModifierMonths(ModifierState state)
    {
        PythonStructTime now = state.Now;
        int? currentDaysInMonth = Ptc.DaysInMonth(now.Month, now.Year);
        if (state.Offset == 0)
        {
            state.SourceTime = state.StartOf(now with { Day = currentDaysInMonth ?? throw NoneAsInteger() });
        }
        else if (state.Offset == 2)
        {
            int day = now.Day == currentDaysInMonth ? Ptc.DaysInMonth(now.Month + 1, now.Year) ?? throw NoneAsInteger() : now.Day;
            state.SourceTime = TimeTuple(Inc(state.Start(now.Month, day), month: 1));
        }
        else
        {
            state.SourceTime = TimeTuple(Inc(state.Start(now.Month, 1), month: state.Offset));
        }

        state.Context.UpdateAccuracy(ParseDateTimeContext.AccuracyMonth);
    }

    /// <summary><c>_evalModifier</c> lines 834-849: <c>end of</c> the week (Friday 17:00), a week on for offset 2, or <c>offset</c> weeks on.</summary>
    private static void EvalModifierWeeks(ModifierState state)
    {
        PythonStructTime now = state.Now;
        DateTime target = state.Offset switch
        {
            0 => AddPythonDays(NewPythonDateTime(now.Year, now.Month, now.Day, 17, 0, 0), 4 - now.WeekDay),
            2 => AddPythonDays(state.Start(now.Month, now.Day), 7),
            _ => AddPythonDays(state.Start(now.Month, now.Day), 7L * state.Offset),
        };
        state.SourceTime = TimeTuple(target);
        state.Context.UpdateAccuracy(ParseDateTimeContext.AccuracyWeek);
    }

    /// <summary><c>_evalModifier</c> lines 851-864: <c>end of</c> the day (17:00, half-day accuracy too), the next day for offset 2, or <c>offset</c> days on.</summary>
    private static void EvalModifierDays(ModifierState state)
    {
        PythonStructTime now = state.Now;
        if (state.Offset == 0)
        {
            state.SourceTime = now with { Hour = 17, Minute = 0, Second = 0 };
            state.Context.UpdateAccuracy(ParseDateTimeContext.AccuracyHalfDay);
        }
        else
        {
            DateTime start = state.Offset == 2
                ? NewPythonDateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second)
                : state.Start(now.Month, now.Day);
            state.SourceTime = TimeTuple(AddPythonDays(start, state.Offset == 2 ? 1 : state.Offset));
        }

        state.Context.UpdateAccuracy(ParseDateTimeContext.AccuracyDay);
    }

    /// <summary><c>_evalModifier</c> lines 866-873: the start of this hour for <c>end of</c>, else <c>offset</c> hours on from it.</summary>
    private static void EvalModifierHours(ModifierState state)
    {
        PythonStructTime now = state.Now;
        state.SourceTime = state.Offset == 0
            ? now with { Minute = 0, Second = 0 }
            : TimeTuple(AddTimedeltaSeconds(NewPythonDateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0), state.Offset * 3600.0));
        state.Context.UpdateAccuracy(ParseDateTimeContext.AccuracyHour);
    }

    /// <summary><c>_evalModifier</c> lines 875-883: 31 December for <c>end of</c>, a year on for offset 2, or 1 January <c>offset</c> years on.</summary>
    private static void EvalModifierYears(ModifierState state)
    {
        PythonStructTime now = state.Now;
        state.SourceTime = state.Offset switch
        {
            0 => now with { Month = 12, Day = 31 },
            2 => now with { Year = now.Year + 1 },
            _ => state.StartOf(now with { Year = now.Year + state.Offset, Month = 1, Day = 1 }),
        };
        state.Context.UpdateAccuracy(ParseDateTimeContext.AccuracyYear);
    }

    /// <summary>
    /// <c>_evalModifier</c> lines 898-940: <c>eod</c> parses the weekday and sets 17:00 (<c>getSource('eod')</c>
    /// always answers, so line 909's None test is left out); other modifiers move to the weekday by
    /// <see cref="CalculateDowDelta"/>, and a non-relative one (<c>before</c>, <c>after</c>, <c>ago</c>,
    /// <c>from</c>) applies the parsed text before it in its direction.
    /// </summary>
    private void EvalModifierWeekday(ModifierState state, string weekday)
    {
        ParseDateTimeContext context = state.Context;
        if (state.Modifier == "eod")
        {
            context.UpdateAccuracy(ParseDateTimeContext.AccuracyHour);
            state.SourceTime = Ptc.GetSource("eod", NestedParse(weekday, state.SourceTime).Value);
            context.UpdateAccuracy(ParseDateTimeContext.AccuracyHalfDay);
        }
        else
        {
            bool relativeModifier = !WeekRelativeModifiers.Contains(state.Modifier);
            int wkdy = Ptc.Locale.WeekdayOffsets.TryGetValue(weekday, out int found)
                ? found
                : throw new PythonException("KeyError", PythonText.Repr(weekday));
            int diff = CalculateDowDelta(state.Now.WeekDay, wkdy, relativeModifier ? 0 : state.Offset, Ptc.DowParseStyle, Ptc.CurrentDowParseStyle);
            DateTime target = AddPythonDays(state.Start(state.Now.Month, state.Now.Day), diff);
            if (state.Chunk1.Length != 0 && relativeModifier)
            {
                target = ApplyChunkBeforeWeekday(state, target);
            }

            state.SourceTime = TimeTuple(target);
        }

        context.UpdateAccuracy(ParseDateTimeContext.AccuracyDay);
    }

    /// <summary>
    /// <c>_evalModifier</c> lines 929-937: <c>one day before thursday</c> parses <c>chunk1</c> and, when it
    /// gives a date or time, moves the weekday by its <c>time.mktime</c> difference from the source in
    /// the modifier's direction. A missing source time raises <c>time.mktime</c>'s <c>TypeError</c>.
    /// </summary>
    private DateTime ApplyChunkBeforeWeekday(ModifierState state, DateTime target)
    {
        (PythonStructTime t, ParseDateTimeContext subContext) = NestedParse(state.Chunk1, state.SourceTime);
        if (!subContext.HasDateOrTime)
        {
            return target;
        }

        PythonStructTime source = state.SourceTime
            ?? throw new PythonException("TypeError", "Tuple or struct_time argument required");
        double delta = MkTime(t) - MkTime(source);
        state.Chunk1 = string.Empty;
        return AddTimedeltaSeconds(target, delta * state.Offset);
    }

    /// <summary>
    /// <c>_evalModifier</c> lines 952-1010: the unit and the rest parsed as the source time (a month
    /// name moved <c>offset</c> years; line 973's weekday test is left out, as <c>CRE_WEEKDAY</c>
    /// matches any weekday unit case-blind at line 898 first), then <c>chunk1</c> parsed with its last number multiplied by the offset, then
    /// a <c>re_sources</c> modifier's time of day.
    /// </summary>
    private void EvalModifierText(ModifierState state)
    {
        string unit = PythonStrings.Strip(state.Unit);
        if (unit.Length != 0)
        {
            ParseUnitAfterModifier(state, unit);
        }

        state.Chunk1 = PythonStrings.Strip(state.Chunk1);
        if (state.Chunk1.Length != 0)
        {
            ParseChunkBeforeModifier(state);
        }

        PythonStructTime? sTime = Ptc.GetSource(state.Modifier, state.SourceTime);
        if (sTime is not null)
        {
            state.SourceTime = sTime;
            state.Context.UpdateAccuracy(ParseDateTimeContext.AccuracyHalfDay);
        }
    }

    /// <summary><c>_evalModifier</c> lines 960-983: <c>'%s %s' % (unit, chunk2)</c> parsed as the source time.</summary>
    private void ParseUnitAfterModifier(ModifierState state, string unit)
    {
        (PythonStructTime t, ParseDateTimeContext subContext) = NestedParse($"{unit} {state.Chunk2}", state.SourceTime);
        string u = unit.ToLowerInvariant();
        if (subContext.HasDate && (Ptc.Locale.Months.Contains(u) || Ptc.Locale.ShortMonths.Contains(u)))
        {
            t = TimeTuple(Inc(NewPythonDateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute, t.Second), year: state.Offset));
        }

        if (subContext.HasDateOrTime)
        {
            state.SourceTime = t;
            state.Chunk2 = string.Empty;
        }
    }

    /// <summary><c>_evalModifier</c> lines 985-1003: <c>chunk1</c>, its last <c>CRE_NUMBER</c> multiplied by the offset, parsed as the source time.</summary>
    private void ParseChunkBeforeModifier(ModifierState state)
    {
        string chunk1 = state.Chunk1;
        Match? m = Ptc.Compiled("CRE_NUMBER").Matches(chunk1).LastOrDefault();
        if (m is not null)
        {
            double qty = QuantityToReal(m.Value) * state.Offset;
            chunk1 = chunk1[..m.Index] + PythonFloat.Repr(qty) + chunk1[(m.Index + m.Length)..];
        }

        (PythonStructTime t, ParseDateTimeContext subContext) = NestedParse(chunk1, state.SourceTime);
        state.Chunk1 = string.Empty;
        if (subContext.HasDateOrTime)
        {
            state.SourceTime = t;
        }
    }

    /// <summary><c>pattern.match(text)</c>: the pattern's match at the start of the text, or <see langword="null"/>.</summary>
    private Match? MatchesAtStart(string creName, string text)
    {
        Match m = Ptc.Compiled(creName).Match(text);
        return m.Success && m.Index == 0 ? m : null;
    }

    /// <summary>
    /// <c>time.mktime(t)</c>: the seconds since the epoch of a local time, its offset from the time
    /// provider's local zone (the <c>tm_isdst</c> hint is not consulted).
    /// </summary>
    private double MkTime(PythonStructTime t)
    {
        DateTime local = new DateTime(t.Year, 1, 1, 0, 0, 0, DateTimeKind.Unspecified)
            .AddMonths(t.Month - 1).AddDays(t.Day - 1).AddHours(t.Hour).AddMinutes(t.Minute).AddSeconds(t.Second);
        TimeSpan offset = Ptc.TimeProvider.LocalTimeZone.GetUtcOffset(local);
        return (local - offset - DateTime.UnixEpoch).TotalSeconds;
    }

    /// <summary>The <c>TypeError</c> a None day raises where an int is needed.</summary>
    private static PythonException NoneAsInteger() =>
        new("TypeError", "'NoneType' object cannot be interpreted as an integer");

    /// <summary>The locals <c>_evalModifier</c> shares between its branches.</summary>
    private sealed class ModifierState(
        ParseDateTimeContext context, string modifier, int offset, PythonStructTime now, string chunk1, PythonStructTime? sourceTime)
    {
        /// <summary>Gets <c>ctx</c>, the open context.</summary>
        public ParseDateTimeContext Context { get; } = context;

        /// <summary>Gets <c>modifier</c>.</summary>
        public string Modifier { get; } = modifier;

        /// <summary>Gets <c>offset</c>, the modifier's <c>Modifiers</c> value.</summary>
        public int Offset { get; } = offset;

        /// <summary>Gets <c>(yr, mth, dy, hr, mn, sec, wd, yd, isdst)</c>: the source time, or <c>time.localtime()</c>.</summary>
        public PythonStructTime Now { get; } = now;

        /// <summary>Gets <c>startHour</c>.</summary>
        public int StartHour { get; init; }

        /// <summary>Gets <c>startMinute</c>, 0.</summary>
        public int StartMinute => 0;

        /// <summary>Gets <c>startSecond</c>, 0.</summary>
        public int StartSecond => 0;

        /// <summary>Gets or sets <c>chunk1</c>.</summary>
        public string Chunk1 { get; set; } = chunk1;

        /// <summary>Gets or sets <c>chunk2</c>.</summary>
        public string Chunk2 { get; set; } = string.Empty;

        /// <summary>Gets or sets <c>unit</c>.</summary>
        public string Unit { get; set; } = string.Empty;

        /// <summary>Gets or sets <c>sourceTime</c>.</summary>
        public PythonStructTime? SourceTime { get; set; } = sourceTime;

        /// <summary><c>datetime.datetime(yr, month, day, startHour, startMinute, startSecond)</c>.</summary>
        public DateTime Start(int month, int day) =>
            NewPythonDateTime(Now.Year, month, day, StartHour, StartMinute, StartSecond);

        /// <summary>The tuple with its time of day set to the start time.</summary>
        public PythonStructTime StartOf(PythonStructTime time) =>
            time with { Hour = StartHour, Minute = StartMinute, Second = StartSecond };
    }
}
