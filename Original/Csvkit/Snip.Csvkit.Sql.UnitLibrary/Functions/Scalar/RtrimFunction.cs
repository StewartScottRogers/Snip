using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>rtrim(X,Y)</c> and <c>rtrim(X)</c> (<c>lang_corefunc.html</c>): X with any and all characters that appear in Y
/// removed from the right, spaces when Y is omitted. <see cref="SqlTrimming"/> does the work.
/// </summary>
/// <param name="argumentCount">1, or 2 with the characters to remove.</param>
internal sealed class RtrimFunction(int argumentCount) : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "rtrim";

    /// <inheritdoc/>
    public int ArgumentCount => argumentCount;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments) => SqlTrimming.Trim(arguments, fromStart: false, fromEnd: true);

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register()
    {
        SqlFunctionRegistry.BuiltIn.Add(new RtrimFunction(1));
        SqlFunctionRegistry.BuiltIn.Add(new RtrimFunction(2));
    }
}
