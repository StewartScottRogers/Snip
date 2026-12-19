using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>like(X,Y)</c> and <c>like(X,Y,Z)</c> (<c>lang_corefunc.html</c>): <c>Y LIKE X [ESCAPE Z]</c>, the pattern first, so
/// 1 or 0 (<see cref="SqlLikePattern"/> matches). Observed, sqlite3 3.50.4: NULL when any argument is NULL, but an escape
/// that is not one character is <c>ESCAPE expression must be a single character</c> even then; numbers are read as text.
/// </summary>
/// <param name="argumentCount">2, or 3 with an escape character.</param>
internal sealed class LikeFunction(int argumentCount) : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "like";

    /// <inheritdoc/>
    public int ArgumentCount => argumentCount;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments)
    {
        int? escape = arguments.Count == 3 ? EscapeOf(arguments[2]) : null;
        if (SqlScalarArguments.AnyNull(arguments))
        {
            return SqlValue.Null;
        }

        bool matched = SqlLikePattern.IsMatch(SqlScalarArguments.ToText(arguments[1]), SqlScalarArguments.ToText(arguments[0]), escape);
        return SqlTruth.ToValue(matched);
    }

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register()
    {
        SqlFunctionRegistry.BuiltIn.Add(new LikeFunction(2));
        SqlFunctionRegistry.BuiltIn.Add(new LikeFunction(3));
    }

    private static int? EscapeOf(SqlValue escape)
    {
        if (escape.IsNull)
        {
            return null;
        }

        System.Text.Rune[] characters = SqlScalarArguments.Characters(SqlScalarArguments.ToText(escape));
        return characters.Length == 1 ? characters[0].Value : throw new SqlException("ESCAPE expression must be a single character");
    }
}
