using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Evaluation;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// One trigger as a statement fires it: for each row its WHEN clause, then its statements, which read the row as <c>OLD</c> and
/// <c>NEW</c> (<c>lang_createtrigger.html</c>). SQLite's <c>recursive_triggers</c> is off by default, so a trigger that is
/// running is not fired again, by itself or through others (observed).
/// </summary>
/// <param name="context">The context its statements run in.</param>
/// <param name="trigger">The trigger.</param>
/// <param name="definition">Its definition.</param>
internal sealed class SqlTriggerProgram(SqlStatementContext context, SqlTrigger trigger, SqlCreateTriggerStatement definition)
{
    /// <summary>How many triggers may be running, each fired by the one before: the pinned shell's <c>trigger_depth</c> limit (observed).</summary>
    internal const int MaximumDepth = 100;

    /// <summary>Whether it runs before the row is written, or instead.</summary>
    internal bool IsBefore => definition.Time != SqlTriggerTime.After;

    /// <summary>Runs it for one row.</summary>
    /// <param name="table">The table, or the view's rows.</param>
    /// <param name="old">The row before the write, or null for an INSERT.</param>
    /// <param name="written">The row after it, or null for a DELETE.</param>
    /// <returns>False when <c>RAISE(IGNORE)</c> ended it.</returns>
    /// <exception cref="SqlException">A statement of it fails, another RAISE ends it, or <c>too many levels of trigger recursion</c>.</exception>
    internal bool Run(SqlTable table, SqlTableRow? old, SqlTableRow? written)
    {
        HashSet<SqlTrigger> running = context.Outcome.RunningTriggers;
        if (running.Contains(trigger))
        {
            return true;
        }

        if (running.Count == MaximumDepth)
        {
            throw new SqlException("too many levels of trigger recursion");
        }

        running.Add(trigger);
        try
        {
            RunFor(ScopeOf(table, old, written));
            return true;
        }
        catch (SqlRaisedException raised)
        {
            return raised.Action == SqlConflictResolution.Ignore ? false : throw context.ErrorOf(raised.Action, raised.Message);
        }
        finally
        {
            running.Remove(trigger);
        }
    }

    // The names of the row that is not there, such as OLD for an INSERT, do not resolve (observed: no such column: old.a).
    private SqlTableRowScope ScopeOf(SqlTable table, SqlTableRow? old, SqlTableRow? written)
    {
        SqlTableRowScope? oldRow = old is null ? null : RowScope("old", old, null);
        return written is null ? oldRow! : RowScope("new", written, oldRow);

        SqlTableRowScope RowScope(string name, SqlTableRow row, SqlTableRowScope? outer) =>
            new(context, table, name, row.RowId, [.. row.Values]) { AnswersToSchema = false, AnswersToBareNames = false, Outer = outer };
    }

    private void RunFor(SqlTableRowScope row)
    {
        if (definition.When is SqlExpression when && context.Evaluator.IsTrue(when, row) != true)
        {
            return;
        }

        SqlStatementContext inner = context.WithTriggerRow(row);
        foreach (SqlStatement statement in definition.Body)
        {
            Run(inner, statement);
        }
    }

    private static void Run(SqlStatementContext inner, SqlStatement statement)
    {
        switch (statement)
        {
            case SqlInsertStatement insert:
                SqlInsertRun.Run(inner, insert);
                break;
            case SqlUpdateStatement update:
                SqlUpdateRun.Run(inner, update);
                break;
            case SqlDeleteStatement delete:
                SqlDeleteRun.Run(inner, delete);
                break;
            default:
                inner.Select.Execute((SqlSelectStatement)statement, inner.TriggerRow);
                break;
        }
    }
}
