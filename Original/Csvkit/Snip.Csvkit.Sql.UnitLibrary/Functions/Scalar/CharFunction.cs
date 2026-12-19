using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>char(X1,X2,...,XN)</c> (<c>lang_corefunc.html</c>): a string of the characters whose Unicode code points are the
/// integers X1 to XN; <c>char()</c> is the empty string. Observed, sqlite3 3.50.4: each argument is read as an integer, so
/// NULL and <c>'abc'</c> are the character U+0000 and <c>72.9</c> is <c>H</c>; a code point below 0 or above U+10FFFF is
/// U+FFFD. SQLite writes a surrogate code point (U+D800 to U+DFFF) as its three bytes, which are not UTF-8; .NET text
/// cannot hold them, so it is U+FFFD here.
/// </summary>
internal sealed class CharFunction : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "char";

    /// <inheritdoc/>
    public int ArgumentCount => SqlFunctionRegistry.AnyArgumentCount;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments) =>
        SqlValue.FromText(SqlScalarArguments.Join(arguments.Select(argument => CharacterOf(SqlScalarArguments.ToInteger(argument)))));

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new CharFunction());

    private static Rune CharacterOf(long codePoint) =>
        codePoint is >= 0 and <= 0x10FFFF && Rune.IsValid((int)codePoint) ? new Rune((int)codePoint) : Rune.ReplacementChar;
}
