using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>ltrim(X,Y)</c> and <c>ltrim(X)</c> (<c>lang_corefunc.html</c>): X with any and all characters that appear in Y
/// removed from the left, spaces when Y is omitted. <see cref="SqlTrimming"/> does the work.
/// </summary>
/// <param name="argumentCount">1, or 2 with the characters to remove.</param>
internal sealed class LtrimFunction(int argumentCount) : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "ltrim";

    /// <inheritdoc/>
    public int ArgumentCount => argumentCount;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments) => SqlTrimming.Trim(arguments, fromStart: true, fromEnd: false);

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register()
    {
        SqlFunctionRegistry.BuiltIn.Add(new LtrimFunction(1));
        SqlFunctionRegistry.BuiltIn.Add(new LtrimFunction(2));
    }
}
