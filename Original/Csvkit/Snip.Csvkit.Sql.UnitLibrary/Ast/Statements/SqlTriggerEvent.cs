namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>The kinds of write that fire a trigger (sqlite.org <c>lang_createtrigger.html</c>).</summary>
public enum SqlTriggerEvent
{
    /// <summary><c>INSERT</c>, and <c>REPLACE</c>.</summary>
    Insert,

    /// <summary><c>UPDATE</c>, and an upsert's <c>DO UPDATE</c>.</summary>
    Update,

    /// <summary><c>DELETE</c>.</summary>
    Delete,
}
