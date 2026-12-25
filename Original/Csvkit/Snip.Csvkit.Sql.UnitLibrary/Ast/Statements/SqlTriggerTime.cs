namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>When a trigger runs (sqlite.org <c>lang_createtrigger.html</c>).</summary>
public enum SqlTriggerTime
{
    /// <summary><c>BEFORE</c> the row is written, the default.</summary>
    Before,

    /// <summary><c>AFTER</c> the row is written.</summary>
    After,

    /// <summary><c>INSTEAD OF</c> a write to a view.</summary>
    InsteadOf,
}
