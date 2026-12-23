using System.Globalization;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Compound;

/// <summary>
/// A compound select's ORDER BY (<c>lang_select.html</c> section 4), each term an alias for one result column: past any
/// COLLATE, an integer is its ordinal (<c>Nth ORDER BY term out of range - should be between 1 and N</c>); else the
/// SELECTs are searched left to right for a result column whose alias the term is, or whose expression it is (a column
/// reference by name, ignoring case, its table only where both give one), else <c>Nth ORDER BY term does not match any
/// column in the result set</c>. The collation is the term's COLLATE, else the compound column's. Equal rows keep their
/// order.
/// </summary>
internal sealed class SqlCompoundOrdering
{
    private readonly IReadOnlyList<SqlOrderingTermPlan> terms;

    private SqlCompoundOrdering(IReadOnlyList<SqlOrderingTermPlan> terms) => this.terms = terms;

    /// <summary>Plans the terms against the compound's SELECTs and columns.</summary>
    /// <param name="orderBy">The terms as written.</param>
    /// <param name="parts">The compound's SELECTs and VALUES, left to right.</param>
    /// <param name="columns">The columns whose collations compare the compound's rows.</param>
    /// <param name="noSources">A frame with no FROM column, for reading an ordinal.</param>
    /// <exception cref="SqlException">A term names no result column.</exception>
    internal static SqlCompoundOrdering Plan(IReadOnlyList<SqlOrderingTerm> orderBy, IReadOnlyList<SqlSelectBody> parts, IReadOnlyList<SqlSelectedColumn> columns, SqlSelectFrame noSources)
    {
        Lazy<IReadOnlyList<Part>> items = new(() => [.. parts.Select(part => PartOf(part, noSources))]);
        return new SqlCompoundOrdering([.. orderBy.Select((term, index) => PlanTerm(term, index + 1, items, columns, noSources))]);
    }

    /// <summary>The rows in order.</summary>
    internal IEnumerable<IReadOnlyList<SqlValue>> Apply(IReadOnlyList<IReadOnlyList<SqlValue>> rows) =>
        terms.Count == 0 ? rows : rows.OrderBy(row => row, Comparer<IReadOnlyList<SqlValue>>.Create(Compare));

    private int Compare(IReadOnlyList<SqlValue> x, IReadOnlyList<SqlValue> y) =>
        terms.Select(term => term.Compare(x[term.ResultIndex!.Value], y[term.ResultIndex!.Value])).FirstOrDefault(order => order != 0);

    private static SqlOrderingTermPlan PlanTerm(SqlOrderingTerm term, int position, Lazy<IReadOnlyList<Part>> items, IReadOnlyList<SqlSelectedColumn> columns, SqlSelectFrame noSources)
    {
        SqlExpression bare = SqlColumnNames.WithoutCollate(term.Expression);
        int index = OrdinalOf(bare, position, columns.Count, noSources)
            ?? items.Value.Select(part => IndexIn(part, bare)).FirstOrDefault(found => found is not null)
            ?? throw new SqlException(string.Create(CultureInfo.InvariantCulture, $"{SqlOrdinals.Of(position)} ORDER BY term does not match any column in the result set"));
        string? explicitName = SqlComparisonCollation.ExplicitName(term.Expression);
        SqlCollation collation = explicitName is not null ? SqlCollations.Find(explicitName) : columns[index].FindCollation() ?? SqlCollations.Binary;
        return new SqlOrderingTermPlan(index, null, new SqlValueComparer(collation), term);
    }

    private static int? OrdinalOf(SqlExpression bare, int position, int count, SqlSelectFrame noSources)
    {
        if (SqlOrdering.SmallIntegerOf(bare, noSources) is not int ordinal)
        {
            return null;
        }

        return ordinal >= 1 && ordinal <= count
            ? ordinal - 1
            : throw new SqlException(string.Create(CultureInfo.InvariantCulture, $"{SqlOrdinals.Of(position)} ORDER BY term out of range - should be between 1 and {count}"));
    }

    private static Part PartOf(SqlSelectBody part, SqlSelectFrame noSources)
    {
        if (part is not SqlSelectCore core)
        {
            return new Part([], SqlRelation.Empty);
        }

        SqlCorePlan plan = SqlCorePlan.Make(core, new SqlSelectStatement([], core, [], null, null), noSources.Context.Executor, noSources.Context.Outer);
        return new Part(plan.Projection.Items, plan.Relation);
    }

    private static int? IndexIn(Part part, SqlExpression bare)
    {
        if (!CanName(part, bare))
        {
            return null;
        }

        int found = AliasIndexIn(part.Items, bare) ?? part.Items.ToList().FindIndex(item => IsSameColumn(part.Relation, item, bare));
        return found >= 0 ? found : null;
    }

    // A qualified term names columns only in a SELECT one of whose sources it names.
    private static bool CanName(Part part, SqlExpression bare) =>
        bare is not SqlColumnExpression { Table: not null } qualified
            || part.Relation.Sources.Any(source => source.AnswersTo(qualified.Schema, qualified.Table));

    private static int? AliasIndexIn(IReadOnlyList<SqlProjectionItem> items, SqlExpression bare)
    {
        int index = bare is SqlColumnExpression { Schema: null, Table: null } name
            ? items.ToList().FindIndex(item => item.Alias is not null && SqlNames.Match(item.Alias, name.Name))
            : -1;
        return index >= 0 ? index : null;
    }

    // Of a * column the name alone counts, or its table's INTEGER PRIMARY KEY by a rowid's name (observed).
    private static bool IsSameColumn(SqlRelation relation, SqlProjectionItem item, SqlExpression bare) => item.Column is SqlBoundColumn column
        ? bare is SqlColumnExpression reference && (IsNameOf(reference, column) || relation.FirstSlotOf(reference) == column.Slots[0])
        : IsSameExpression(relation, bare, SqlColumnNames.WithoutCollate(item.Expression!));

    private static bool IsNameOf(SqlColumnExpression reference, SqlBoundColumn column) =>
        SqlNames.Match(reference.Name, column.Column.Name) && (reference.Table is null || column.Source.AnswersTo(reference.Schema, reference.Table));

    private static bool IsSameExpression(SqlRelation relation, SqlExpression term, SqlExpression expression) =>
        term is SqlColumnExpression left && expression is SqlColumnExpression right ? IsSameColumn(relation, left, right) : term.Equals(expression);

    // Three names mean the rowid, and so may an INTEGER PRIMARY KEY's, so where one is written what the names reach counts.
    private static bool IsSameColumn(SqlRelation relation, SqlColumnExpression left, SqlColumnExpression right) =>
        SqlRowIdNames.Has(left.Name) || SqlRowIdNames.Has(right.Name)
            ? relation.AreSameColumn(left, right) || (left.IsDoubleQuoted && left == right)
            : IsSameColumnName(left, right);

    private static bool IsSameColumnName(SqlColumnExpression left, SqlColumnExpression right) =>
        SqlNames.Match(left.Name, right.Name) && (left.Table is null || right.Table is null || SqlNames.Match(left.Table, right.Table));

    /// <summary>One SELECT of the compound as ORDER BY searches it: its result columns and its FROM clause.</summary>
    private sealed record Part(IReadOnlyList<SqlProjectionItem> Items, SqlRelation Relation);
}
