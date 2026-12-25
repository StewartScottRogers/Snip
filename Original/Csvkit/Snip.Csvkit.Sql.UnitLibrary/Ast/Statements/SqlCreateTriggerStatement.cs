namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>
/// <c>CREATE [TEMP] TRIGGER [IF NOT EXISTS] name [BEFORE|AFTER|INSTEAD OF] event ON table [FOR EACH ROW] [WHEN expr] BEGIN ... END</c>
/// (sqlite.org <c>lang_createtrigger.html</c>).
/// </summary>
/// <param name="IsTemporary">True for <c>TEMP</c> or <c>TEMPORARY</c>.</param>
/// <param name="IfNotExists">True for <c>IF NOT EXISTS</c>.</param>
/// <param name="Trigger">The trigger's name.</param>
/// <param name="Time">When it runs.</param>
/// <param name="Event">The kind of write that fires it.</param>
/// <param name="UpdateOf">The columns of <c>UPDATE OF</c>, or empty when an UPDATE of any fires it.</param>
/// <param name="On">The table or view it is on.</param>
/// <param name="When">The <c>WHEN</c> condition, or null.</param>
/// <param name="Body">Its statements, one or more: each an INSERT, UPDATE, DELETE or SELECT.</param>
/// <param name="Definition">
/// The text SQLite keeps in <c>sqlite_schema</c> after <c>CREATE TRIGGER </c>, from the trigger's name without its schema to END (observed).
/// </param>
/// <param name="Named">Every table, view and table-valued function that a SELECT or FROM clause in it names.</param>
public sealed record SqlCreateTriggerStatement(
    bool IsTemporary,
    bool IfNotExists,
    SqlQualifiedName Trigger,
    SqlTriggerTime Time,
    SqlTriggerEvent Event,
    SqlList<string> UpdateOf,
    SqlQualifiedName On,
    SqlExpression? When,
    SqlList<SqlStatement> Body,
    string Definition,
    SqlList<SqlQualifiedName> Named) : SqlStatement;
