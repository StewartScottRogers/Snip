using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Grouping;

/// <summary>One GROUP BY term, planned: how a row's value for it is read, and the collation rows are compared under.</summary>
/// <param name="ValueOf">Reads the term's value in a row.</param>
/// <param name="Comparer">SQLite's order under the term's collation; NULLs equal each other.</param>
internal sealed record SqlGroupKey(Func<SqlSelectFrame, SqlValue> ValueOf, SqlValueComparer Comparer);
