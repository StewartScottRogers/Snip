using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// The rows of an <c>UPDATE ... FROM</c> (<c>lang_update.html</c> 2.2): the table joined to the FROM clause, each of its
/// rows changed once however many joined rows WHERE is true for. SQLite leaves open which of those it takes; here it is
/// the last in scan order, as the shell does wherever it makes no automatic index (observed).
/// </summary>
internal sealed class SqlUpdateFromRun
{
    private readonly SqlStatementContext context;
    private readonly SqlTable table;
    private readonly SqlUpdateStatement update;
    private readonly SqlRowAssignments assignments;
    private readonly SqlRelation fromRelation;
    private readonly SqlJoinPlan joins;
    private readonly SqlRelation relation;

    /// <summary>
    /// Reads the FROM clause and checks every name, in SQLite's order: the columns set, the FROM clause with its ON
    /// conditions, which see only the FROM clause, the values, then WHERE (observed).
    /// </summary>
    /// <exception cref="SqlException">
    /// A name does not resolve, or <c>target object/alias may not appear in FROM clause: t</c>.
    /// </exception>
    internal SqlUpdateFromRun(SqlStatementContext context, SqlTable table, SqlUpdateStatement update, SqlTableSource from)
    {
        this.context = context;
        this.table = table;
        this.update = update;
        assignments = SqlRowAssignments.Plan(table, update.Assignments, _ => { });
        (fromRelation, joins) = new SqlFromCompiler(context.Select, context.TriggerRow, readsRowIds: true).Compile(from);
        SqlReferenceCheck references = new(context.Select.Environment.Functions);
        CheckJoins(references);
        SqlSource target = new(update.Alias ?? table.Name, table.Schema, true, table.SelectColumns, fromRelation.Width)
        {
            RowIdIndex = table.PrimaryKey is null && !table.IsViewRows ? table.Key.AliasColumn ?? table.Columns.Count : null,
            VirtualColumns = table.VirtualColumns,
        };
        relation = new SqlRelation([.. fromRelation.Sources, target], [.. fromRelation.Visible, .. target.BoundColumns()]);
        SqlSelectFrame names = FrameOf(relation.NullRow(), true);
        assignments.CheckNames(references, names);
        references.Check(update.Where, names, false);
        RequireTargetNotIn(from);
    }

    /// <summary>
    /// The rows found, in scan order, the values to set all computed before the first is written. Another row that is by then
    /// where one was found gets those of that one, and keeps its own in the columns not set (observed). A view's row is found once for
    /// each joined row (observed).
    /// </summary>
    internal IReadOnlyList<SqlFoundRow> Find()
    {
        SqlExpressionEvaluator evaluator = context.Evaluator;
        SqlFrameContext fromContext = new(context.Select, fromRelation, context.TriggerRow);
        SqlValue[][] fromRows = [.. joins.Rows(fromRelation.Width, (on, row) => evaluator.IsTrue(on, new SqlSelectFrame(fromContext, row)) == true)];
        List<SqlFoundRow> found = [];
        foreach (long rowId in table.RowIds)
        {
            SqlValue[] row = table.FindRow(rowId)!;
            IEnumerable<SqlSelectFrame> matches = fromRows
                .Select(fromRow => FrameOf([.. fromRow, .. row, SqlValue.FromInteger(rowId)], false))
                .Where(frame => update.Where is null || evaluator.IsTrue(update.Where, frame) == true);
            foreach (SqlSelectFrame match in table.IsViewRows ? matches : matches.TakeLast(1))
            {
                SqlValue[] values = assignments.ValuesIn(evaluator, match);
                found.Add(new SqlFoundRow(rowId, row, assignments.ChangeOf(rowId, values), moved => assignments.ChangeOf(moved, values)));
            }
        }

        return found;
    }

    // Observed: SQLite reads a joined FROM clause as a subquery of all its columns, so two sources of one name that share a
    // column are an error even when nothing names it.
    private void CheckJoins(SqlReferenceCheck references)
    {
        SqlStarExpansion.Expand(new SqlStarResultColumn(null), fromRelation);
        SqlSelectFrame names = new(new SqlFrameContext(context.Select, fromRelation, context.TriggerRow) { ResolvesOnly = true }, fromRelation.NullRow());
        foreach (SqlExpression on in joins.Conditions())
        {
            references.Check(on, names, false);
        }
    }

    private SqlSelectFrame FrameOf(SqlValue[] joined, bool resolvesOnly) =>
        new(new SqlFrameContext(context.Select, relation, context.TriggerRow) { ResolvesOnly = resolvesOnly }, joined);

    private void RequireTargetNotIn(SqlTableSource from)
    {
        string name = update.Alias ?? table.Name;
        if (TablesOf(from).Any(read => SqlNameComparer.Instance.Equals(read.Alias ?? read.Table.Name, name) && IsTarget(read.Table)))
        {
            throw new SqlException($"target object/alias may not appear in FROM clause: {name}");
        }
    }

    // A name the WITH clause gives a table is that table, not the target (observed).
    private bool IsTarget(SqlQualifiedName name) =>
        context.FindTableOrView(name) is SqlTableOrView found && found.Schema == table.Schema && found.Name == table.Name
        && (name.Schema is not null || !update.With.Any(common => SqlNameComparer.Instance.Equals(common.Name, name.Name)));

    private static IEnumerable<SqlTableReference> TablesOf(SqlTableSource source) => source switch
    {
        SqlJoinSource join => TablesOf(join.Left).Concat(TablesOf(join.Right)),
        SqlTableReference reference => [reference],
        _ => [],
    };
}
