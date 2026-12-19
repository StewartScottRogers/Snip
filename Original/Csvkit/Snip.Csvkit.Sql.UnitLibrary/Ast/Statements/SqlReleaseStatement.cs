namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary><c>RELEASE [SAVEPOINT] name</c> (sqlite.org <c>lang_savepoint.html</c>).</summary>
/// <param name="Name">The savepoint's name, without quotes.</param>
public sealed record SqlReleaseStatement(string Name) : SqlStatement;
