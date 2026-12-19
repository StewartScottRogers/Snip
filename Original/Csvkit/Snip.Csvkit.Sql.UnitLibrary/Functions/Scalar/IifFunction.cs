using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>iif(B1,V1,...)</c> and its alias <c>if()</c> (<c>lang_corefunc.html</c>): the value Vn of the first Bn that is
/// true, else the last argument when the count is odd, else NULL; at least two arguments. A condition is read as WHERE
/// reads it (<see cref="SqlTruth"/>): <c>iif('x', 'y', 'n')</c> is <c>n</c>, <c>iif(0.5, 'y', 'n')</c> <c>y</c>
/// (observed, sqlite3 3.50.4). SQLite evaluates it as a CASE expression; here every argument is evaluated first.
/// </summary>
/// <param name="name"><c>iif</c> or <c>if</c>.</param>
internal sealed class IifFunction(string name) : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => name;

    /// <inheritdoc/>
    public int ArgumentCount => SqlFunctionRegistry.AnyArgumentCount;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments)
    {
        SqlScalarArguments.RequireAtLeast(Name, arguments, 2);
        for (int condition = 0; condition + 1 < arguments.Count; condition += 2)
        {
            if (SqlTruth.IsTrue(arguments[condition]) == true)
            {
                return arguments[condition + 1];
            }
        }

        return arguments.Count % 2 == 1 ? arguments[^1] : SqlValue.Null;
    }

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register()
    {
        SqlFunctionRegistry.BuiltIn.Add(new IifFunction("iif"));
        SqlFunctionRegistry.BuiltIn.Add(new IifFunction("if"));
    }
}
