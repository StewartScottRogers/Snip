using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>randomblob(N)</c> (<c>lang_corefunc.html</c>): an N-byte BLOB of pseudo-random bytes; if N is less than 1, a 1-byte
/// random BLOB. Observed, sqlite3 3.50.4: N is read as an integer (NULL is 0, <c>2.5</c> is 2, <c>'3'</c> is 3); N above a
/// billion is <c>string or blob too big</c>. Its bytes cannot be pinned against SQLite's; tests pin the length, and the
/// bytes through a given source.
/// </summary>
/// <param name="fillRandomBytes">Fills a buffer with random bytes.</param>
internal sealed class RandomblobFunction(Action<Span<byte>> fillRandomBytes) : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "randomblob";

    /// <inheritdoc/>
    public int ArgumentCount => 1;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments)
    {
        byte[] bytes = new byte[Math.Max(SqlScalarArguments.RequireLength(SqlScalarArguments.ToInteger(arguments[0])), 1)];
        fillRandomBytes(bytes);
        return SqlValue.FromBlob(bytes);
    }

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new RandomblobFunction(RandomNumberGenerator.Fill));
}
