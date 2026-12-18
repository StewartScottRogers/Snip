namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>What a DROP statement removes.</summary>
public enum SqlDropObjectKind
{
    /// <summary><c>DROP TABLE</c> (sqlite.org <c>lang_droptable.html</c>).</summary>
    Table,

    /// <summary><c>DROP INDEX</c> (sqlite.org <c>lang_dropindex.html</c>).</summary>
    Index,

    /// <summary><c>DROP VIEW</c> (sqlite.org <c>lang_dropview.html</c>).</summary>
    View,

    /// <summary><c>DROP TRIGGER</c> (sqlite.org <c>lang_droptrigger.html</c>).</summary>
    Trigger,
}
