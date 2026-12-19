namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>An index <c>CREATE INDEX</c> made: kept as a name for DROP INDEX and, when UNIQUE, enforced.</summary>
/// <param name="Name">The index's name as created.</param>
/// <param name="Table">The table it indexes.</param>
/// <param name="Unique">Its keys when it is UNIQUE, else null.</param>
internal sealed record SqlIndex(string Name, SqlTable Table, SqlUniqueIndex? Unique);
