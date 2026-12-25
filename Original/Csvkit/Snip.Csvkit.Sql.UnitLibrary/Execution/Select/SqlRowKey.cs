using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>Something that finds a table's rows without a scan: its rowid, or the key of a unique index of plain columns that has every row.</summary>
/// <param name="Terms">The columns that must each equal a value.</param>
/// <param name="IsRowId">Whether it is the rowid, which no row lacks; a term of another key may be NULL.</param>
/// <param name="Find">
/// Every row whose terms equal the values, none of them NULL, in scan order. A damaged database file can hold several.
/// </param>
internal sealed record SqlRowKey(IReadOnlyList<SqlRowKeyTerm> Terms, bool IsRowId, Func<SqlValue[], IReadOnlyList<long>> Find);
