using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>unicode(X)</c> (<c>lang_corefunc.html</c>): the numeric Unicode code point of the first character of the string X.
/// Observed, sqlite3 3.50.4: NULL for NULL and for an empty string or BLOB; a number or BLOB is read as its text
/// (<c>unicode(65)</c> is 54, the code point of <c>6</c>).
/// </summary>
internal sealed class UnicodeFunction : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "unicode";

    /// <inheritdoc/>
    public int ArgumentCount => 1;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments)
    {
        string text = arguments[0].IsNull ? string.Empty : SqlScalarArguments.ToText(arguments[0]);
        return text.Length == 0 ? SqlValue.Null : SqlValue.FromInteger(text.EnumerateRunes().First().Value);
    }

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new UnicodeFunction());
}
