using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>A column reference resolved in the current row.</summary>
/// <param name="Value">The column's value in the row.</param>
/// <param name="Affinity">The column's type affinity (<c>datatype3.html</c> section 3.2), used by comparisons.</param>
/// <param name="Collation">The column's collating sequence, BINARY unless its definition says otherwise (section 7.1).</param>
public sealed record SqlColumnBinding(SqlValue Value, SqlAffinity Affinity, SqlCollation Collation)
{
    /// <summary>Whether the row is a trigger's <c>OLD</c> or <c>NEW</c>, which no statement of the trigger changes.</summary>
    internal bool IsOfTriggerRow { get; init; }
}
