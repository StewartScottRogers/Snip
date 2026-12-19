using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>lower(X)</c> (<c>lang_corefunc.html</c>): X with all ASCII characters converted to lower case. Only ASCII is folded,
/// as in a build without ICU (<c>lower('ÀBC')</c> folds only B and C); a number or BLOB is read as its text and the
/// result is TEXT; NULL for NULL.
/// </summary>
internal sealed class LowerFunction : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "lower";

    /// <inheritdoc/>
    public int ArgumentCount => 1;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments) =>
        arguments[0].IsNull ? SqlValue.Null : SqlValue.FromText(SqlAsciiCase.ToLower(SqlScalarArguments.ToText(arguments[0])));

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new LowerFunction());
}
