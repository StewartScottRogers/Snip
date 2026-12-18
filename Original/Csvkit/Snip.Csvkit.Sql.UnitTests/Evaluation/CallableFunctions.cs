using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Evaluation;

/// <summary>Registries of hand-written functions for evaluation tests; the real functions are other tasks' files.</summary>
internal static class CallableFunctions
{
    /// <summary>A registry holding only <c>lower(x)</c>, which folds ASCII letters of its text to lower case.</summary>
    internal static SqlFunctionRegistry LowerOnly()
    {
        SqlFunctionRegistry functions = new();
        functions.Add(new LowerFunction());
        return functions;
    }

    private sealed class LowerFunction : IScalarFunction
    {
        public string Name => "lower";

        public int ArgumentCount => 1;

        public SqlValue Invoke(IReadOnlyList<SqlValue> arguments) => SqlValue.FromText(SqlAsciiCase.ToLower(arguments[0].Text));
    }
}
