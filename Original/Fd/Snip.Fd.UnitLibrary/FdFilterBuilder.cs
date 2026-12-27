using Snip.Fd.Filters;
using Snip.Fd.Options;

namespace Snip.Fd;

/// <summary>Builds the entry filter fd's patterns, <c>-e</c>, <c>-t</c>, <c>-o</c>, <c>-S</c>, <c>--changed-within</c> and <c>--changed-before</c> options ask for.</summary>
internal static class FdFilterBuilder
{
    /// <summary>Builds the filter, reading the time options before the patterns, as fd does.</summary>
    /// <param name="options">The parsed command line.</param>
    /// <param name="clock">The clock a duration given to a time option counts back from.</param>
    /// <param name="isWindows">Whether to do as fd for Windows, which searches for a pattern that only hidden names match.</param>
    /// <param name="afterTimes">Run once the time options are read and before the patterns are, where fd looks for <c>-l</c>'s <c>ls</c>.</param>
    /// <returns>The filter; an option not given filters nothing.</returns>
    /// <exception cref="FormatException">A time value is not a valid date or duration, or a pattern is not valid or can match only entries that are left out.</exception>
    public static EntryFilter Build(FdOptions options, TimeProvider clock, bool isWindows, Action? afterTimes = null)
    {
        TimeConstraint[] times = [.. TimeConstraintsFrom(options.ChangedWithin, TimeConstraintKind.ChangedWithin, clock), .. TimeConstraintsFrom(options.ChangedBefore, TimeConstraintKind.ChangedBefore, clock)];
        afterTimes?.Invoke();
        return new()
        {
            Times = times,
            Patterns = PatternsFrom(options, isWindows),
            Extensions = options.Extensions.Count == 0 ? null : new ExtensionFilter(options.Extensions),
            Types = options.FileTypes.Count == 0 ? null : new TypeFilter(ToEntryTypes(options.FileTypes)),
            Owner = options.Owner,
            Sizes = options.Sizes,
        };
    }

    private static IReadOnlyList<NamePattern> PatternsFrom(FdOptions options, bool isWindows)
    {
        FdPatternRefusals.RefuseOnlyHidden(options, isWindows);
        return NamePattern.CreateAll(options.Patterns, options.Syntax, options.CaseMode);
    }

    /// <summary>Combines <c>-t</c> values; each <see cref="FdFileType"/> has the <see cref="EntryTypes"/> flag of the same name.</summary>
    /// <param name="types">The types given.</param>
    internal static EntryTypes ToEntryTypes(IEnumerable<FdFileType> types) =>
        types.Aggregate(EntryTypes.None, (all, type) => all | Enum.Parse<EntryTypes>(type.ToString()));

    /// <summary>The constraint the last value of a time option sets; fd ignores the earlier ones, even an invalid one.</summary>
    /// <param name="values">Every value given to the option, in order.</param>
    /// <param name="kind">Which option they were given to.</param>
    /// <param name="clock">The clock a duration counts back from.</param>
    /// <returns>No constraint when the option was not given, otherwise one.</returns>
    /// <exception cref="FormatException">The last value is not a valid date or duration; the message is fd's.</exception>
    private static TimeConstraint[] TimeConstraintsFrom(IReadOnlyList<string> values, TimeConstraintKind kind, TimeProvider clock)
    {
        if (values.Count == 0)
        {
            return [];
        }

        string value = values[^1];
        return TimeConstraint.TryParse(value, kind, clock, out TimeConstraint? constraint)
            ? [constraint!]
            : throw new FormatException($"'{value}' is not a valid date or duration. See 'fd --help'.");
    }
}
