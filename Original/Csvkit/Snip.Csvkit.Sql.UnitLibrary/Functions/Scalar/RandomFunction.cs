using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>random()</c> (<c>lang_corefunc.html</c>): a pseudo-random integer between -9223372036854775808 and
/// +9223372036854775807, read from eight random bytes. Its value cannot be pinned against SQLite's; tests pin that it is
/// an INTEGER, and its bytes through a given source.
/// </summary>
/// <param name="fillRandomBytes">Fills a buffer with random bytes.</param>
internal sealed class RandomFunction(Action<Span<byte>> fillRandomBytes) : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "random";

    /// <inheritdoc/>
    public int ArgumentCount => 0;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments)
    {
        Span<byte> bytes = stackalloc byte[sizeof(long)];
        fillRandomBytes(bytes);
        return SqlValue.FromInteger(BitConverter.ToInt64(bytes));
    }

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new RandomFunction(RandomNumberGenerator.Fill));
}
