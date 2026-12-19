namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>The materialization hint of a common table expression (sqlite.org <c>lang_with.html</c>).</summary>
public enum SqlMaterialization
{
    /// <summary>No hint.</summary>
    Default,

    /// <summary><c>AS MATERIALIZED</c>.</summary>
    Materialized,

    /// <summary><c>AS NOT MATERIALIZED</c>.</summary>
    NotMaterialized,
}
