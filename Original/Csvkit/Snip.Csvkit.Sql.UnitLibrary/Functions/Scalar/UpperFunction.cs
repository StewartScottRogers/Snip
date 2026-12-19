using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>upper(X)</c> (<c>lang_corefunc.html</c>): X with all ASCII characters converted to upper case. Only ASCII is folded,
/// as in a build without ICU (<c>upper('àbc')</c> folds only b and c); a number or BLOB is read as its text and the
/// result is TEXT; NULL for NULL.
/// </summary>
internal sealed class UpperFunction : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "upper";

    /// <inheritdoc/>
    public int ArgumentCount => 1;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments) =>
        arguments[0].IsNull ? SqlValue.Null : SqlValue.FromText(SqlAsciiCase.ToUpper(SqlScalarArguments.ToText(arguments[0])));

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new UpperFunction());
}
