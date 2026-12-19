using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.Excel;

/// <summary>The arguments in2csv gives agate-excel's <c>from_xlsx</c> besides the file and the sheet.</summary>
/// <param name="SkipLines">The rows to skip from the top of the sheet (<c>-K</c>).</param>
/// <param name="Header">Whether the first row holds the column names (not <c>-H</c>).</param>
/// <param name="ResetDimensions">Whether <c>--reset-dimensions</c> was given.</param>
/// <param name="PossibleTypes">The <c>TypeTester</c>'s types (<c>column_types</c>).</param>
/// <param name="Warnings">Where Python's warnings go.</param>
internal sealed record XlsxReadOptions(int SkipLines, bool Header, bool ResetDimensions, IReadOnlyList<AgateDataType> PossibleTypes, AgateWarnings Warnings);
