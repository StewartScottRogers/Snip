using System.Globalization;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// <c>x [NOT] IN (...)</c> (sqlite.org <c>lang_expr.html</c> section 8): true when x equals a member, NULL when it equals
/// none but a comparison was NULL, false otherwise; an empty right side makes IN false and NOT IN true even for a NULL x.
/// A list's values have no affinity (<c>a = +x</c>, <c>datatype3.html</c> section 4.2) and compare with x's collation
/// (section 7.1). Observed from sqlite3 3.50.4: a list of one value that refers to no column compares as
/// <c>x = +y</c>, its explicit COLLATE counting too (<c>'a' IN ('A' COLLATE NOCASE)</c> is 1, with a second value 0,
/// and <c>'X' IN (a COLLATE NOCASE)</c> is 0); a row value's list members of another size are
/// <c>IN(...) element has 1 term - expected 2</c>, checked before any is compared. A subquery's or table's rows compare
/// as <c>x = y</c>, with their columns' affinity and collation.
/// </summary>
internal sealed class SqlInEvaluator(SqlExpressionEvaluator evaluator)
{
    /// <summary><c>x [NOT] IN (value, ...)</c>.</summary>
    internal SqlValue EvaluateList(SqlInListExpression membership, ISqlEvaluationScope scope)
    {
        if (membership.Values.Count == 0)
        {
            return SqlTruth.ToValue(membership.IsNegated);
        }

        SqlComparand operand = evaluator.EvaluateComparand(membership.Operand, scope);
        bool keepsCollation = membership.Values.Count == 1 && !ReferencesColumn(membership.Values[0]);
        List<SqlComparand> members = [.. membership.Values.Select(value => AsListMember(evaluator.EvaluateComparand(value, scope), keepsCollation))];
        members.ForEach(member => RequireSameShape(operand, member));
        return Find(operand, members, membership.IsNegated);
    }

    /// <summary><c>x [NOT] IN (SELECT ...)</c>.</summary>
    internal SqlValue EvaluateSelect(SqlInSelectExpression membership, ISqlEvaluationScope scope) =>
        EvaluateRows(membership.Operand, membership.IsNegated, scope.RunSubquery(membership.Select), scope);

    /// <summary><c>x [NOT] IN table</c> or <c>x [NOT] IN function(...)</c>.</summary>
    internal SqlValue EvaluateTable(SqlInTableExpression membership, ISqlEvaluationScope scope) =>
        EvaluateRows(membership.Operand, membership.IsNegated, scope.ReadTable(membership), scope);

    private static SqlComparand AsListMember(SqlComparand member, bool keepsCollation) =>
        member with
        {
            Items = [.. member.Items.Select(item => keepsCollation
                ? item with { Affinity = SqlAffinity.None, ColumnCollation = null }
                : SqlOperand.Plain(null, item.Value))],
        };

    private static bool ReferencesColumn(SqlExpression expression) =>
        expression is SqlColumnExpression || SqlExpressionChildren.Of(expression).Any(ReferencesColumn);

    private static void RequireSameShape(SqlComparand operand, SqlComparand member)
    {
        if (operand.Matches(member))
        {
            return;
        }

        if (!operand.IsRow)
        {
            throw new SqlException("row value misused");
        }

        int terms = member.Items.Count;
        throw new SqlException(string.Create(
            CultureInfo.InvariantCulture,
            $"IN(...) element has {terms} term{(terms == 1 ? string.Empty : "s")} - expected {operand.Items.Count}"));
    }

    private static SqlValue Find(SqlComparand operand, IEnumerable<SqlComparand> members, bool isNegated)
    {
        bool sawNull = false;
        foreach (SqlComparand member in members)
        {
            bool? equal = SqlComparison.AreEqual(operand, member);
            if (equal == true)
            {
                return SqlTruth.ToValue(!isNegated);
            }

            sawNull |= equal is null;
        }

        return SqlTruth.ToValue(sawNull ? null : isNegated);
    }

    private SqlValue EvaluateRows(SqlExpression operandExpression, bool isNegated, SqlSubqueryResult result, ISqlEvaluationScope scope)
    {
        SqlComparand operand = evaluator.EvaluateComparand(operandExpression, scope);
        return Find(operand, SqlSubqueryRows.ToMembers(result, operand), isNegated);
    }
}
