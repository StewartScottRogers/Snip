namespace Snip.Csvkit.In2csv.Xls;

/// <summary>
/// The bounds that keep a damaged or hostile xls file from taking unbounded time or memory, where xlrd has none
/// (ADR-0223). A workbook Excel wrote reads each record once and stays far below them.
/// </summary>
/// <param name="ReadPasses">How many times over a workbook's records may be read, as when many sheets claim the same position.</param>
/// <param name="ReadAllowance">The record bytes that may be read besides those passes, so that a small file is never refused.</param>
/// <param name="Cells">The cells, empty ones included, all the tables made from one opened workbook may hold.</param>
/// <param name="Characters">The characters of text those cells may hold, a shared string counted once per cell.</param>
internal sealed record XlsLimits(int ReadPasses, long ReadAllowance, long Cells, long Characters)
{
    /// <summary>Gets the bounds in2csv reads with: two full 65,536 by 256 sheets of cells, and 512 Mi characters.</summary>
    public static XlsLimits Default { get; } = new(8, 1 << 24, 1 << 25, 1 << 29);
}
