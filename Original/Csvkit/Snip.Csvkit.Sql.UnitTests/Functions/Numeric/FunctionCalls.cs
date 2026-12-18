using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sql.UnitTests.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Functions.Numeric;

/// <summary>
/// Calls a built-in scalar function through <see cref="SqlFunctionRegistry.BuiltIn"/>, as SQL would, so each test also
/// shows the function registers itself. Arguments are SQL literals (<see cref="StoredValues.Literal"/>) separated by
/// <c>"; "</c>, and the result is written as the sqlite3 shell shows <c>typeof(x) || ':' || x</c>.
/// </summary>
internal static class FunctionCalls
{
    internal static string Scalar(string name, string arguments)
    {
        SqlValue[] values = arguments.Length == 0
            ? []
            : [.. arguments.Split("; ").Select(StoredValues.Literal)];
        Assert.IsTrue(
            SqlFunctionRegistry.BuiltIn.TryFindScalar(name, values.Length, out IScalarFunction? function),
            $"{name}() taking {values.Length} arguments is registered.");
        return StoredValues.Describe(function.Invoke(values));
    }
}
