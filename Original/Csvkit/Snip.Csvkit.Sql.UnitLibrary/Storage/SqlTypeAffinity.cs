namespace Snip.Csvkit.Sql.Storage;

/// <summary>
/// The affinity of a declared column type, by the five rules of <c>datatype3.html</c> section 3.1 ("Determination Of
/// Column Affinity") in the order shown. Substrings match without regard to ASCII case, and anything in the type name,
/// such as <c>(255)</c>, is simply part of the text searched.
/// </summary>
public static class SqlTypeAffinity
{
    /// <summary>Rules 1 to 4: the first whose substrings the type contains gives the affinity.</summary>
    private static readonly (SqlAffinity Affinity, string[] Substrings)[] Rules =
    [
        (SqlAffinity.Integer, ["INT"]),
        (SqlAffinity.Text, ["CHAR", "CLOB", "TEXT"]),
        (SqlAffinity.Blob, ["BLOB"]),
        (SqlAffinity.Real, ["REAL", "FLOA", "DOUB"]),
    ];

    /// <summary>The affinity a column declared with <paramref name="declaredType"/> has.</summary>
    /// <param name="declaredType">The declared type name, or <see langword="null"/> or empty when none was given.</param>
    /// <returns>INTEGER, TEXT, BLOB, REAL or NUMERIC.</returns>
    public static SqlAffinity OfDeclaredType(string? declaredType)
    {
        string type = SqlAsciiCase.ToUpper(declaredType ?? string.Empty);
        if (type.Length == 0)
        {
            // Rule 3: "if no type is specified then the column has affinity BLOB"; rules 1 and 2 cannot match empty text.
            return SqlAffinity.Blob;
        }

        foreach ((SqlAffinity affinity, string[] substrings) in Rules)
        {
            if (Array.Exists(substrings, substring => type.Contains(substring, StringComparison.Ordinal)))
            {
                return affinity;
            }
        }

        return SqlAffinity.Numeric;
    }
}
