namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// One side of a comparison: a single operand, or a row value of two or more (sqlite.org <c>rowvalue.html</c>). Two
/// sides compare only when both are scalars or both are rows of one size; otherwise SQLite reports
/// <c>row value misused</c>.
/// </summary>
/// <param name="Items">The operands, one for a scalar.</param>
/// <param name="IsRow">True for a row value.</param>
internal sealed record SqlComparand(IReadOnlyList<SqlOperand> Items, bool IsRow)
{
    /// <summary>A single operand.</summary>
    internal static SqlComparand Scalar(SqlOperand operand) => new([operand], false);

    /// <summary>True when the two sides can be compared item by item.</summary>
    internal bool Matches(SqlComparand other) => IsRow == other.IsRow && Items.Count == other.Items.Count;
}
