namespace Snip.Csvkit.Csvjoin;

/// <summary>The join csvjoin's <c>main</c> runs (<c>csvkit/utilities/csvjoin.py</c> lines 92-116).</summary>
public enum CsvjoinKind
{
    /// <summary>No <c>-c</c>: each table joined to the last on row number, as a full outer join (lines 113-116).</summary>
    Sequential,

    /// <summary><c>-c</c> alone: an inner join, left to right (lines 109-112).</summary>
    Inner,

    /// <summary><c>--left</c>: left outer joins, left to right (lines 92-95).</summary>
    Left,

    /// <summary><c>--right</c>: left outer joins from the last table, right to left (lines 96-104).</summary>
    Right,

    /// <summary><c>--outer</c>: full outer joins, left to right (lines 105-108).</summary>
    Outer,
}
