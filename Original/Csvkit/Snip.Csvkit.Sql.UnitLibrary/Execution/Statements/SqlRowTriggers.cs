using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// The triggers that one statement's writes to a table or view fire, by their event and the columns of <c>UPDATE OF</c>, which
/// match what SET names and not what changes (<c>lang_createtrigger.html</c>). Observed: the latest made runs first; those
/// of the schema <c>temp</c> on a table of <c>main</c> run before its own, in an order of SQLite's hash table, for which this has
/// the order they were made in.
/// </summary>
internal sealed class SqlRowTriggers
{
    private readonly SqlTableOrView on;
    private readonly SqlTrigger? unrunnable;
    private readonly SqlTriggerProgram[] before;
    private readonly SqlTriggerProgram[] after;

    /// <summary>Finds the triggers.</summary>
    /// <param name="context">The statement.</param>
    /// <param name="on">The table or view it writes to.</param>
    /// <param name="triggerEvent">What it does.</param>
    /// <param name="columnsSet">The names an UPDATE sets, as written; empty for another statement.</param>
    /// <param name="conflict">What the statement does about a conflict, which the triggers' statements then do too; null when it does not say.</param>
    internal SqlRowTriggers(SqlStatementContext context, SqlTableOrView on, SqlTriggerEvent triggerEvent, IReadOnlyCollection<string> columnsSet, SqlConflictResolution? conflict)
    {
        this.on = on;
        unrunnable = on.Triggers.Find(trigger => trigger.Definition is null);
        SqlTriggerProgram[] fired = [.. InFiringOrder(on)
            .Where(trigger => trigger.Definition is SqlCreateTriggerStatement definition && IsFiredBy(definition, triggerEvent, columnsSet))
            .Select(trigger => new SqlTriggerProgram(context.ForTrigger(trigger.Schema, conflict), trigger, trigger.Definition!))];
        before = [.. fired.Where(program => program.IsBefore)];
        after = [.. fired.Where(program => !program.IsBefore)];
    }

    /// <summary>Whether the table or view has no trigger to run for the statement, and none that Snip cannot run.</summary>
    internal bool IsEmpty => unrunnable is null && before.Length == 0 && after.Length == 0;

    /// <summary>Whether any runs before a row is written, or instead.</summary>
    internal bool HasBefore => before.Length > 0;

    /// <summary>
    /// Holds a statement to writing no row while the table or view has a trigger that Snip cannot run, whatever its event may be, as
    /// what it does would be missing. A statement with no row to write fires none. Called before the first row is written.
    /// </summary>
    /// <param name="rows">How many rows the statement is about to write.</param>
    /// <exception cref="SqlException">There is one; the message, which is Snip's own, names it.</exception>
    internal void RequireRunnableFor(int rows)
    {
        if (rows > 0 && unrunnable is not null)
        {
            throw new SqlException($"cannot write to {on.Kind} {SqlPrintableName.Of(on.Name)}: Snip does not run its trigger {SqlPrintableName.Of(unrunnable.Name)}");
        }
    }

    /// <summary>Runs the BEFORE or INSTEAD OF triggers for a row.</summary>
    /// <param name="table">The table, or the view's rows.</param>
    /// <param name="old">The row before the write, or null for an INSERT.</param>
    /// <param name="written">The row after it, or null for a DELETE.</param>
    /// <returns>False when one raised IGNORE: the rest do not run and the row is not written.</returns>
    internal bool RunBefore(SqlTable table, SqlTableRow? old, SqlTableRow? written) => Array.TrueForAll(before, program => program.Run(table, old, written));

    /// <summary>Runs the AFTER triggers for a row; when one raises IGNORE the rest do not run.</summary>
    /// <param name="table">The table.</param>
    /// <param name="old">The row before the write, or null for an INSERT.</param>
    /// <param name="written">The row after it, or null for a DELETE.</param>
    internal void RunAfter(SqlTable table, SqlTableRow? old, SqlTableRow? written) => Array.TrueForAll(after, program => program.Run(table, old, written));

    private static IEnumerable<SqlTrigger> InFiringOrder(SqlTableOrView on) =>
        [.. on.Triggers.Where(trigger => trigger.Schema != on.Schema), .. Enumerable.Reverse(on.Triggers).Where(trigger => trigger.Schema == on.Schema)];

    private static bool IsFiredBy(SqlCreateTriggerStatement trigger, SqlTriggerEvent triggerEvent, IReadOnlyCollection<string> columnsSet) =>
        trigger.Event == triggerEvent
        && (trigger.UpdateOf.Count == 0 || trigger.UpdateOf.Any(column => columnsSet.Contains(column, SqlNameComparer.Instance)));
}
