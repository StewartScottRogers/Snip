namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>
/// <c>CREATE [TEMP] TABLE [IF NOT EXISTS] name (columns, constraints) [options]</c>, or
/// <c>CREATE TABLE name AS select</c> (sqlite.org <c>lang_createtable.html</c>).
/// </summary>
/// <param name="IsTemporary">True for <c>TEMP</c> or <c>TEMPORARY</c>.</param>
/// <param name="IfNotExists">True for <c>IF NOT EXISTS</c>.</param>
/// <param name="Table">The table's name.</param>
/// <param name="Columns">The column definitions; empty for the <c>AS select</c> form.</param>
/// <param name="Constraints">The table constraints, or empty.</param>
/// <param name="AsSelect">The SELECT of the <c>AS select</c> form, or null.</param>
/// <param name="IsWithoutRowId">True for the <c>WITHOUT ROWID</c> option.</param>
/// <param name="IsStrict">True for the <c>STRICT</c> option.</param>
public sealed record SqlCreateTableStatement(bool IsTemporary, bool IfNotExists, SqlQualifiedName Table, SqlList<SqlColumnDefinition> Columns, SqlList<SqlTableConstraint> Constraints, SqlSelectStatement? AsSelect, bool IsWithoutRowId, bool IsStrict) : SqlStatement;
