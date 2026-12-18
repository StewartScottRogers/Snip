namespace Snip.Csvkit.In2csv.Excel;

/// <summary>One of a workbook's sheets, in the order <c>workbook.xml</c> lists them (<c>wb._sheets</c>).</summary>
/// <param name="Title">The sheet's name.</param>
/// <param name="Worksheet">The worksheet, or <see langword="null"/> for a chartsheet, which holds no cells.</param>
internal sealed record XlsxSheet(string Title, XlsxWorksheet? Worksheet);
