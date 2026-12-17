namespace Snip.Bat.Paging.Ranges;

/// <summary>Where a line falls against a set of line ranges, as bat 0.27.0's <c>RangeCheckResult</c>.</summary>
public enum RangeCheckResult
{
    /// <summary>The line is inside at least one range.</summary>
    InRange,

    /// <summary>The line is before the first range or between two ranges.</summary>
    BeforeOrBetweenRanges,

    /// <summary>The line is past every range; nothing after it can be in one.</summary>
    AfterLastRange,
}
