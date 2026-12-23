using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.In2csv.Xls;

/// <summary>The arguments in2csv gives agate-excel's <c>from_xls</c> besides the file and the sheets.</summary>
/// <param name="SkipLines">The rows to skip from the top of the sheet (<c>-K</c>).</param>
/// <param name="Header">Whether the first row holds the column names (not <c>-H</c>).</param>
/// <param name="PossibleTypes">The <c>TypeTester</c>'s types (<c>column_types</c>).</param>
/// <param name="Warnings">Where Python's warnings go.</param>
/// <param name="Limits">The bounds on the cells and text the tables may hold.</param>
internal sealed record XlsReadOptions(int SkipLines, bool Header, IReadOnlyList<AgateDataType> PossibleTypes, AgateWarnings Warnings, XlsLimits Limits);
