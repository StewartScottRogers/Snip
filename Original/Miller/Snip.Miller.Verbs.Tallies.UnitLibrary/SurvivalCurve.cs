namespace Snip.Miller.Verbs.Tallies;

/// <summary>
/// The Kaplan-Meier estimate of a survival curve from right-censored data, translated from <c>duration/survfunc.go</c> of
/// github.com/kshedden/statmodel, which mlr 6.24.0 links (BSD-3-Clause, Copyright 2018 Kerby Shedden, ADR-0262).
/// </summary>
internal static class SurvivalCurve
{
    /// <summary>Estimates the curve.</summary>
    /// <param name="observations">Each subject's time, and whether the event happened then; otherwise the subject was censored.</param>
    /// <returns>The curve after each time an event happened, and after the last time whether one did or not, by time.</returns>
    public static IReadOnlyList<(double Time, double Survival)> Estimate(IReadOnlyCollection<(double Time, bool IsEvent)> observations)
    {
        TimeCounts[] times = CountByTime(observations);
        double atRisk = times.Sum(time => time.Subjects);
        double survival = 1;
        List<(double Time, double Survival)> curve = [];
        for (int index = 0; index < times.Length; index++)
        {
            TimeCounts counts = times[index];
            if (counts.Events > 0 || index == times.Length - 1)
            {
                survival *= 1 - (counts.Events / atRisk);
                curve.Add((counts.Time, survival));
            }

            atRisk -= counts.Subjects;
        }

        return curve;
    }

    private static TimeCounts[] CountByTime(IReadOnlyCollection<(double Time, bool IsEvent)> observations) =>
        [.. observations.GroupBy(observation => observation.Time).Select(CountOf).OrderBy(counts => counts.Time)];

    /// <summary>
    /// Counts the subjects of one time. Go's map finds nothing under NaN, so a subject whose time is NaN counts as neither;
    /// and it keeps the last key written, which decides between 0 and -0.
    /// </summary>
    private static TimeCounts CountOf(IGrouping<double, (double Time, bool IsEvent)> group) => double.IsNaN(group.Key)
        ? new TimeCounts(group.Key, 0, 0)
        : new TimeCounts(group.Last().Time, group.Count(observation => observation.IsEvent), group.Count());

    private readonly record struct TimeCounts(double Time, double Events, double Subjects);
}
