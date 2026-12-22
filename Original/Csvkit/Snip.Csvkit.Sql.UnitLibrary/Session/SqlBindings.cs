using System.Globalization;
using Snip.Csvkit.Sql.Lexing;

namespace Snip.Csvkit.Sql.Session;

/// <summary>
/// The check CPython's <c>sqlite3</c> makes that a statement is given as many values as it has parameters
/// (<c>bind_parameters</c>, <c>Modules/_sqlite/cursor.c</c>, v3.14.0).
/// </summary>
internal static class SqlBindings
{
    /// <summary>Throws CPython's error unless <paramref name="supplied"/> values are what the statement needs.</summary>
    internal static void Require(int needed, int supplied)
    {
        if (needed != supplied)
        {
            throw new SqlException(string.Create(
                CultureInfo.InvariantCulture,
                $"Incorrect number of bindings supplied. The current statement uses {needed}, and there are {supplied} supplied."), PythonSqliteErrorClass.ProgrammingError);
        }
    }

    /// <summary>
    /// How many values a parsed statement needs: its largest parameter number (<c>lang_expr.html</c> section 4). <c>?NNN</c>
    /// is number NNN; <c>?</c>, and a name not seen before, is one more than the largest so far.
    /// </summary>
    internal static int CountNeeded(string sql)
    {
        int largest = 0;
        HashSet<string> names = [];
        foreach (SqlToken token in SqlLexer.Tokenize(sql))
        {
            if (token.Kind == SqlTokenKind.Parameter)
            {
                largest = LargestWith(token.Text, largest, names);
            }
        }

        return largest;
    }

    private static int LargestWith(string parameter, int largest, HashSet<string> names)
    {
        if (parameter == "?")
        {
            return largest + 1;
        }

        if (parameter[0] == '?')
        {
            return Math.Max(largest, int.Parse(parameter.AsSpan(1), CultureInfo.InvariantCulture));
        }

        return names.Add(parameter) ? largest + 1 : largest;
    }
}
