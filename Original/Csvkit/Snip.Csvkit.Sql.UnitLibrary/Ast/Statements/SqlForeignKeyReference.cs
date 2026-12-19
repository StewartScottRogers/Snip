namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>
/// The <c>REFERENCES table [(columns)]</c> of a foreign key (sqlite.org <c>syntax/foreign-key-clause.html</c>). Its
/// ON DELETE, ON UPDATE, MATCH and DEFERRABLE parts are parsed and not kept: foreign keys are not enforced unless
/// <c>PRAGMA foreign_keys</c> is on (sqlite.org <c>quirks.html</c> section 4), which nothing here turns on.
/// </summary>
/// <param name="Table">The parent table's name, without quotes.</param>
/// <param name="Columns">The parent key's column names, or empty for its primary key.</param>
public sealed record SqlForeignKeyReference(string Table, SqlList<string> Columns);
