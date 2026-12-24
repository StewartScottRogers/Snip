using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// The shape of a FROM clause's rows: its sources side by side, and the columns an unqualified name or a bare <c>*</c>
/// sees, which leave out the right side of each USING or NATURAL join's merged columns (<c>lang_select.html</c>
/// section 2.2).
/// </summary>
/// <param name="sources">The tables and subqueries, left to right.</param>
/// <param name="visible">The columns an unqualified name or <c>*</c> sees, in order.</param>
internal sealed class SqlRelation(IReadOnlyList<SqlSource> sources, IReadOnlyList<SqlBoundColumn> visible)
{
    /// <summary>A SELECT without FROM: no sources, one row of no values.</summary>
    internal static SqlRelation Empty { get; } = new([], []);

    /// <summary>The tables and subqueries, left to right.</summary>
    internal IReadOnlyList<SqlSource> Sources { get; } = sources;

    /// <summary>The columns an unqualified name or <c>*</c> sees, in order.</summary>
    internal IReadOnlyList<SqlBoundColumn> Visible { get; } = visible;

    /// <summary>How many values a row of the whole FROM clause holds.</summary>
    internal int Width => Sources.Sum(source => source.Width);

    /// <summary>A row of NULLs.</summary>
    internal SqlValue[] NullRow()
    {
        SqlValue[] row = new SqlValue[Width];
        Array.Fill(row, SqlValue.Null);
        return row;
    }

    /// <summary>
    /// The column a reference names, or null when no source has it. The rowid's names (<see cref="SqlRowIdNames"/>) reach a
    /// source's rowid only when no source the reference may name has a column so named (observed).
    /// </summary>
    /// <exception cref="SqlException"><c>ambiguous column name: name</c>, qualified as written, when two columns answer.</exception>
    internal SqlBoundColumn? Find(SqlColumnExpression column)
    {
        SqlBoundColumn[] matches = MatchesOf(column);
        if (matches.Length > 1)
        {
            string qualifiedName = string.Join('.', new[] { column.Schema, column.Table, column.Name }.OfType<string>());
            throw new SqlException($"ambiguous column name: {qualifiedName}");
        }

        return matches.FirstOrDefault();
    }

    /// <summary>Where in the row the one column a reference names is read first; null when none or several answer.</summary>
    internal int? FirstSlotOf(SqlColumnExpression column) => MatchesOf(column) is [SqlBoundColumn only] ? only.Slots[0] : null;

    /// <summary>True when each reference names one column and it is the same: <c>oid</c> and an INTEGER PRIMARY KEY's name do.</summary>
    internal bool AreSameColumn(SqlColumnExpression left, SqlColumnExpression right) =>
        FirstSlotOf(left) is int slot && FirstSlotOf(right) == slot;

    /// <summary>
    /// The relation of a join: both sides' sources, and their visible columns but for the right column of each merged
    /// pair, which the left column now also reads.
    /// </summary>
    internal static SqlRelation Join(SqlRelation left, SqlRelation right, IReadOnlyList<SqlUsingPair> pairs)
    {
        IEnumerable<SqlBoundColumn> leftVisible = left.Visible.Select(column => Merge(column, pairs));
        IEnumerable<SqlBoundColumn> rightVisible = right.Visible.Where(column => !pairs.Any(pair => pair.Right == column));
        return new SqlRelation([.. left.Sources, .. right.Sources], [.. leftVisible, .. rightVisible]);
    }

    private SqlBoundColumn[] MatchesOf(SqlColumnExpression column)
    {
        SqlBoundColumn[] columns = column.Table is null
            ? [.. Visible.Where(candidate => SqlNames.Match(candidate.Column.Name, column.Name))]
            : [.. SourcesOf(column).SelectMany(source => source.BoundColumns()).Where(bound => SqlNames.Match(bound.Column.Name, column.Name))];
        return columns.Length == 0 && SqlRowIdNames.Has(column.Name)
            ? [.. SourcesOf(column).Select(source => source.BoundRowId()).OfType<SqlBoundColumn>()]
            : columns;
    }

    private IEnumerable<SqlSource> SourcesOf(SqlColumnExpression column) =>
        column.Table is null ? Sources : Sources.Where(source => source.AnswersTo(column.Schema, column.Table));

    private static SqlBoundColumn Merge(SqlBoundColumn column, IReadOnlyList<SqlUsingPair> pairs)
    {
        SqlBoundColumn[] merged = [column, .. pairs.Where(pair => pair.Left == column).Select(pair => pair.Right)];
        return column with { Slots = [.. merged.SelectMany(part => part.Slots)], SlotSources = [.. merged.SelectMany(part => part.SlotSources)] };
    }
}
