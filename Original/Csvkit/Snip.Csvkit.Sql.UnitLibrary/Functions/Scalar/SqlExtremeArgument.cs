using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// What the scalar <c>max(X,Y,...)</c> and <c>min(X,Y,...)</c> share (<c>lang_corefunc.html</c>): NULL when any argument
/// is NULL, else the greatest or least argument in SQLite's order (<see cref="SqlValueComparer"/>, BINARY collation).
/// Observed, sqlite3 3.50.4: of arguments that compare equal, <c>max</c> keeps the first (<c>max(1, 1.0)</c> is 1) and
/// <c>min</c> the last (<c>min(1, 1.0)</c> is 1.0). SQLite compares with the collation of the arguments; the registry's
/// functions see only values, so this is always BINARY.
/// </summary>
internal static class SqlExtremeArgument
{
    /// <summary>The argument kept, where <paramref name="replaces"/> says from a comparison of the kept one with the next whether the next replaces it.</summary>
    internal static SqlValue Choose(string name, IReadOnlyList<SqlValue> arguments, Func<int, bool> replaces)
    {
        SqlScalarArguments.RequireAtLeast(name, arguments, 2);
        if (SqlScalarArguments.AnyNull(arguments))
        {
            return SqlValue.Null;
        }

        SqlValue kept = arguments[0];
        foreach (SqlValue next in arguments.Skip(1))
        {
            kept = replaces(SqlValueComparer.Binary.Compare(kept, next)) ? next : kept;
        }

        return kept;
    }
}
