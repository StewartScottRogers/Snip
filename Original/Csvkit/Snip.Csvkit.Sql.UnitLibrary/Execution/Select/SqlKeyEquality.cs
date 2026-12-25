using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>A condition that a column, compared as it is stored, equals a value that is the same for every row.</summary>
/// <param name="Column">The column's position.</param>
/// <param name="Value">The value, with the comparison's affinity applied.</param>
/// <param name="Collation">The collation the comparison uses.</param>
internal sealed record SqlKeyEquality(int Column, SqlValue Value, SqlCollation Collation)
{
    /// <summary>Whether the equality is what a key finds rows by for one of its terms.</summary>
    internal bool Fits(SqlRowKeyTerm term) => Column == term.Column && (term.Collation is null || term.Collation == Collation);
}
