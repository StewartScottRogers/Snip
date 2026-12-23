using System.Runtime.CompilerServices;
using System.Text;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// The rowid's three names, <c>rowid</c>, <c>oid</c> and <c>_rowid_</c> (<c>lang_createtable.html</c> 3.5), and whether a
/// select core writes one, so that a scan carries rowids only for a core that may read them.
/// </summary>
internal static class SqlRowIdNames
{
    // By the core itself, not its value: a correlated subquery's core runs once for each outer row.
    private static readonly ConditionalWeakTable<SqlSelectCore, StrongBox<bool>> AnswersByCore = [];

    /// <summary>Whether a name is one of the three, without regard to ASCII case.</summary>
    internal static bool Has(string name) =>
        Ascii.EqualsIgnoreCase(name, "rowid") || Ascii.EqualsIgnoreCase(name, "oid") || Ascii.EqualsIgnoreCase(name, "_rowid_");

    /// <summary>
    /// Whether one of the names is written anywhere in a core or its statement's ORDER BY, their subqueries included, as
    /// those may read this core's rows.
    /// </summary>
    internal static bool AreWrittenIn(SqlSelectCore core, IReadOnlyList<SqlOrderingTerm> orderBy) =>
        (!IsWholeTable(core) && AnswersByCore.GetValue(core, static written => new StrongBox<bool>(AreWrittenIn([written]))).Value)
            || (orderBy.Count > 0 && AreWrittenIn(orderBy.Select(term => term.Expression)));

    // "x IN t" makes a new core of this shape for each row, so its answer is not worth keeping.
    private static bool IsWholeTable(SqlSelectCore core) =>
        core.From is SqlTableReference && core.Columns is [SqlStarResultColumn] && HasNoClauses(core);

    private static bool HasNoClauses(SqlSelectCore core) => core.Where is null && core.GroupBy.Count == 0 && core.Having is null;

    private static bool AreWrittenIn(IEnumerable<object> parts)
    {
        Stack<object> unread = new(parts);
        while (unread.TryPop(out object? part))
        {
            if (part is SqlColumnExpression column && Has(column.Name))
            {
                return true;
            }

            foreach (object inside in PartsOf(part).OfType<object>())
            {
                unread.Push(inside);
            }
        }

        return false;
    }

    private static IEnumerable<object?> PartsOf(object part) => part switch
    {
        SqlExpression expression => SqlExpressionParts.Of(expression),
        SqlSelectStatement select => PartsOfSelect(select),
        SqlSelectBody body => PartsOfBody(body),
        _ => PartsOfSource((SqlTableSource)part),
    };

    private static IEnumerable<object?> PartsOfSelect(SqlSelectStatement select) =>
        select.With.Select(common => (object?)common.Select).Concat(select.OrderBy.Select(term => term.Expression)).Concat([select.Body, select.Limit, select.Offset]);

    private static IEnumerable<object?> PartsOfBody(SqlSelectBody body) => body switch
    {
        SqlSelectCore core => PartsOfCore(core),
        SqlCompoundSelect compound => [compound.Left, compound.Right],
        _ => ((SqlValuesBody)body).Rows.SelectMany(row => row),
    };

    private static IEnumerable<object?> PartsOfCore(SqlSelectCore core) =>
        core.Columns.OfType<SqlExpressionResultColumn>().Select(column => (object?)column.Expression).Concat(core.GroupBy).Concat([core.From, core.Where, core.Having]);

    private static IEnumerable<object?> PartsOfSource(SqlTableSource source) => source switch
    {
        SqlJoinSource join => [join.Left, join.Right, join.On],
        SqlSubquerySource subquery => [subquery.Select],
        _ => [],
    };
}
