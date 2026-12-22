namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary><c>CREATE [TEMP] VIEW [IF NOT EXISTS] name [(columns)] AS select</c> (sqlite.org <c>lang_createview.html</c>).</summary>
/// <param name="IsTemporary">True for <c>TEMP</c> or <c>TEMPORARY</c>.</param>
/// <param name="IfNotExists">True for <c>IF NOT EXISTS</c>.</param>
/// <param name="View">The view's name.</param>
/// <param name="Columns">The names given to its columns, or empty when they take the SELECT's.</param>
/// <param name="Select">The SELECT it stands for.</param>
/// <param name="Definition">
/// The text SQLite keeps in <c>sqlite_schema</c> after <c>CREATE VIEW </c>, from the view's name without its schema to the
/// end of the statement: comments there are kept, white space is not (observed).
/// </param>
/// <param name="References">What the SELECT reads and how deeply it nests.</param>
public sealed record SqlCreateViewStatement(bool IsTemporary, bool IfNotExists, SqlQualifiedName View, SqlList<string> Columns, SqlSelectStatement Select, string Definition, SqlSelectReferences References) : SqlStatement;
