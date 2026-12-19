using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>concat(X,...)</c> (<c>lang_corefunc.html</c>): the concatenation of the text of all its non-NULL arguments; the
/// empty string when all are NULL; at least one argument. Numbers and BLOBs are read as text, and the result is TEXT.
/// </summary>
internal sealed class ConcatFunction : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "concat";

    /// <inheritdoc/>
    public int ArgumentCount => SqlFunctionRegistry.AnyArgumentCount;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments)
    {
        SqlScalarArguments.RequireAtLeast(Name, arguments, 1);
        return SqlValue.FromText(string.Concat(arguments.Where(argument => !argument.IsNull).Select(SqlScalarArguments.ToText)));
    }

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new ConcatFunction());
}
