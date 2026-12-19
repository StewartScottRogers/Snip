namespace Snip.Csvkit.Agate.Types.ParseDateTime.Constants;

/// <summary>
/// parsedatetime 2.6's <c>context.py</c> <c>pdtContext</c>: the accuracy flags
/// <c>Calendar.parse</c> found, combined by bitwise or.
/// </summary>
public sealed class ParseDateTimeContext
{
    /// <summary><c>ACU_YEAR = 2 ** 0</c>: "next year", "2014".</summary>
    public const int AccuracyYear = 1;

    /// <summary><c>ACU_MONTH = 2 ** 1</c>: "March", "July 2014".</summary>
    public const int AccuracyMonth = 2;

    /// <summary><c>ACU_WEEK = 2 ** 2</c>: "last week", "next 3 weeks".</summary>
    public const int AccuracyWeek = 4;

    /// <summary><c>ACU_DAY = 2 ** 3</c>: "tomorrow", "July 4th 2014".</summary>
    public const int AccuracyDay = 8;

    /// <summary><c>ACU_HALFDAY = 2 ** 4</c>: "morning", "tonight".</summary>
    public const int AccuracyHalfDay = 16;

    /// <summary><c>ACU_HOUR = 2 ** 5</c>: "18:00", "next hour".</summary>
    public const int AccuracyHour = 32;

    /// <summary><c>ACU_MIN = 2 ** 6</c>: "18:32", "next 10 minutes".</summary>
    public const int AccuracyMinute = 64;

    /// <summary><c>ACU_SEC = 2 ** 7</c>: "18:32:55".</summary>
    public const int AccuracySecond = 128;

    /// <summary><c>ACU_NOW = 2 ** 8</c>: "now".</summary>
    public const int AccuracyNow = 256;

    /// <summary><c>ACU_DATE = ACU_YEAR | ACU_MONTH | ACU_WEEK | ACU_DAY</c>.</summary>
    public const int AccuracyDate = AccuracyYear | AccuracyMonth | AccuracyWeek | AccuracyDay;

    /// <summary><c>ACU_TIME = ACU_HALFDAY | ACU_HOUR | ACU_MIN | ACU_SEC | ACU_NOW</c>.</summary>
    public const int AccuracyTime = AccuracyHalfDay | AccuracyHour | AccuracyMinute | AccuracySecond | AccuracyNow;

    /// <summary><c>_ACCURACY_MAPPING</c>: each flag and its name, in <c>__repr__</c>'s order.</summary>
    private static readonly (int Flag, string Name)[] AccuracyMapping =
    [
        (AccuracyYear, "year"), (AccuracyMonth, "month"), (AccuracyWeek, "week"), (AccuracyDay, "day"),
        (AccuracyHalfDay, "halfday"), (AccuracyHour, "hour"), (AccuracyMinute, "min"),
        (AccuracySecond, "sec"), (AccuracyNow, "now"),
    ];

    /// <summary><c>_ACCURACY_REVERSE_MAPPING</c>: the flag each accuracy name stands for.</summary>
    private static readonly Dictionary<string, int> AccuracyReverseMapping = new(StringComparer.Ordinal)
    {
        ["year"] = AccuracyYear,
        ["years"] = AccuracyYear,
        ["month"] = AccuracyMonth,
        ["months"] = AccuracyMonth,
        ["week"] = AccuracyWeek,
        ["weeks"] = AccuracyWeek,
        ["day"] = AccuracyDay,
        ["days"] = AccuracyDay,
        ["halfday"] = AccuracyHalfDay,
        ["morning"] = AccuracyHalfDay,
        ["afternoon"] = AccuracyHalfDay,
        ["evening"] = AccuracyHalfDay,
        ["night"] = AccuracyHalfDay,
        ["tonight"] = AccuracyHalfDay,
        ["midnight"] = AccuracyHalfDay,
        ["hour"] = AccuracyHour,
        ["hours"] = AccuracyHour,
        ["min"] = AccuracyMinute,
        ["minute"] = AccuracyMinute,
        ["mins"] = AccuracyMinute,
        ["minutes"] = AccuracyMinute,
        ["sec"] = AccuracySecond,
        ["second"] = AccuracySecond,
        ["secs"] = AccuracySecond,
        ["seconds"] = AccuracySecond,
        ["now"] = AccuracyNow,
    };

    /// <summary><c>pdtContext.__init__(accuracy=0)</c>.</summary>
    /// <param name="accuracy">The accuracy flags to start from.</param>
    public ParseDateTimeContext(int accuracy = 0)
    {
        Accuracy = accuracy;
    }

    /// <summary>Gets the accuracy flags, <c>self.accuracy</c>.</summary>
    public int Accuracy { get; private set; }

    /// <summary><c>hasDate</c>: whether the context is accurate to a date.</summary>
    public bool HasDate => (Accuracy & AccuracyDate) != 0;

    /// <summary><c>hasTime</c>: whether the context is accurate to a time.</summary>
    public bool HasTime => (Accuracy & AccuracyTime) != 0;

    /// <summary><c>dateTimeFlag</c>: the old flag code, <c>int(hasDate and 1) | int(hasTime and 2)</c>.</summary>
    public int DateTimeFlag => (HasDate ? 1 : 0) | (HasTime ? 2 : 0);

    /// <summary><c>hasDateOrTime</c>: <c>bool(self.accuracy)</c>.</summary>
    public bool HasDateOrTime => Accuracy != 0;

    /// <summary><c>updateAccuracy(*accuracy)</c> with integer flags: ors each into the accuracy.</summary>
    /// <param name="accuracy">The flags to add.</param>
    public void UpdateAccuracy(params int[] accuracy)
    {
        foreach (int flag in accuracy)
        {
            Accuracy |= flag;
        }
    }

    /// <summary>
    /// <c>updateAccuracy(*accuracy)</c> with names: looks each up in <c>_ACCURACY_REVERSE_MAPPING</c>
    /// (raising <c>KeyError</c> for an unknown one) and ors its flag into the accuracy.
    /// </summary>
    /// <param name="accuracy">The accuracy names to add, such as <c>"days"</c>.</param>
    /// <exception cref="Csv.PythonException">A <c>KeyError</c> for a name the mapping lacks.</exception>
    public void UpdateAccuracy(params string[] accuracy)
    {
        foreach (string name in accuracy)
        {
            if (!AccuracyReverseMapping.TryGetValue(name, out int flag))
            {
                throw new Csv.PythonException("KeyError", "'" + name + "'");
            }

            Accuracy |= flag;
        }
    }

    /// <summary><c>update(context)</c>: ors another context's accuracy into this one.</summary>
    /// <param name="context">The context whose accuracy is added.</param>
    public void Update(ParseDateTimeContext context)
    {
        UpdateAccuracy(context.Accuracy);
    }

    /// <summary><c>__repr__</c>: <c>pdtContext(accuracy=pdtContext.ACU_YEAR | ...)</c>.</summary>
    /// <returns>Python's <c>repr()</c> of the context.</returns>
    public override string ToString()
    {
        List<string> names = [];
        foreach ((int flag, string name) in AccuracyMapping)
        {
            if ((flag & Accuracy) != 0)
            {
                names.Add("pdtContext.ACU_" + name.ToUpperInvariant());
            }
        }

        string accuracyRepr = names.Count > 0 ? "accuracy=" + string.Join(" | ", names) : string.Empty;
        return "pdtContext(" + accuracyRepr + ")";
    }

    /// <summary><c>__eq__</c>: two contexts are equal when their accuracies are.</summary>
    /// <param name="obj">The other object.</param>
    /// <returns>Whether <paramref name="obj"/> is a context with the same accuracy.</returns>
    public override bool Equals(object? obj) => obj is ParseDateTimeContext other && other.Accuracy == Accuracy;

    /// <summary>The hash of the accuracy, so equal contexts hash alike.</summary>
    /// <returns>The accuracy's hash.</returns>
    public override int GetHashCode() => Accuracy.GetHashCode();
}
