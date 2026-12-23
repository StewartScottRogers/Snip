namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// A trigger of a database file (<c>lang_createtrigger.html</c>). It is held and can be dropped, but nothing runs it: a
/// statement that would write to a table that has one fails instead (ADR-0311).
/// </summary>
/// <param name="Schema">The schema it is in.</param>
/// <param name="Name">Its name as created.</param>
/// <param name="On">The table or view it is on, whose <see cref="SqlTableOrView.Triggers"/> lists it.</param>
/// <param name="TableName">The name of <paramref name="On"/> as <c>sqlite_schema</c> has it in the trigger's row, whose letter case may differ.</param>
/// <param name="Sql">Its CREATE TRIGGER text as <c>sqlite_schema</c> keeps it. Its event, WHEN clause and body are not parsed.</param>
internal sealed record SqlTrigger(string Schema, string Name, SqlTableOrView On, string TableName, string Sql);
