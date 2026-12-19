using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.UnitTests.Evaluation;

namespace Snip.Csvkit.Sql.UnitTests.Functions.Scalar;

/// <summary>
/// Evaluates an SQL expression with the built-in functions (<see cref="SqlFunctionRegistry.BuiltIn"/>), so each test
/// also shows its function registers itself. The result is written as the sqlite3 shell shows
/// <c>typeof(x) || ':' || x</c>: <c>integer:3</c>, <c>text:ab</c>, <c>null</c>, and a BLOB as <c>blob:X'00FF'</c>.
/// </summary>
internal static class ScalarCalls
{
    internal static string Describe(string sql) => EvaluatedExpressions.Describe(sql, functions: SqlFunctionRegistry.BuiltIn);

    internal static string ErrorOf(string sql) => EvaluatedExpressions.ErrorOf(sql, functions: SqlFunctionRegistry.BuiltIn);
}
