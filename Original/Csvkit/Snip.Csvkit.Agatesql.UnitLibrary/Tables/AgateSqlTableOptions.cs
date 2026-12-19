using System.Numerics;

namespace Snip.Csvkit.Agatesql.Tables;

/// <summary>
/// The arguments of agate-sql 0.7.3's <c>make_sql_table</c> (<c>agatesql/table.py</c> lines 180-181) after the agate
/// table, as csvsql passes them from its options.
/// </summary>
/// <param name="TableName">The table name (<c>table_name</c>): <c>--tables</c>, the file's stem or <c>stdin</c>.</param>
public sealed record AgateSqlTableOptions(string TableName)
{
    /// <summary>Gets the dialect name (<c>dialect</c>, <c>--dialect</c>), or <see langword="null"/> for none.</summary>
    public string? Dialect { get; init; }

    /// <summary>Gets the schema (<c>db_schema</c>, <c>--db-schema</c>), or <see langword="null"/> for none.</summary>
    public string? DbSchema { get; init; }

    /// <summary>Gets a value indicating whether lengths, precisions and NOT NULL are generated (<c>constraints</c>, false with <c>--no-constraints</c>).</summary>
    public bool Constraints { get; init; } = true;

    /// <summary>Gets the column names of the UNIQUE constraint (<c>unique_constraint</c>, <c>--unique-constraint</c> split on commas); empty for none.</summary>
    public IReadOnlyList<string> UniqueConstraint { get; init; } = [];

    /// <summary>Gets the shortest text column length (<c>min_col_len</c>, <c>--min-col-len</c>, default 1).</summary>
    public BigInteger MinColLen { get; init; } = BigInteger.One;

    /// <summary>Gets the multiplier of the longest text value's length (<c>col_len_multiplier</c>, <c>--col-len-multiplier</c>, default 1).</summary>
    public BigInteger ColLenMultiplier { get; init; } = BigInteger.One;
}
