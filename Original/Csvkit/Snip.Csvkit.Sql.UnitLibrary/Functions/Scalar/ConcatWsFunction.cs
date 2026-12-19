using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>concat_ws(SEP,X,...)</c> (<c>lang_corefunc.html</c>): the text of all non-NULL arguments after the first, with the
/// separator SEP between them; NULL when SEP is NULL; at least two arguments. Observed, sqlite3 3.50.4: a separator goes
/// before an argument only once something has been written, so a leading empty string adds none
/// (<c>concat_ws(',', '', 'b')</c> is <c>b</c>) but a later one does (<c>concat_ws(',', 'a', '', 'b')</c> is
/// <c>a,,b</c>).
/// </summary>
internal sealed class ConcatWsFunction : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "concat_ws";

    /// <inheritdoc/>
    public int ArgumentCount => SqlFunctionRegistry.AnyArgumentCount;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments)
    {
        SqlScalarArguments.RequireAtLeast(Name, arguments, 2);
        if (arguments[0].IsNull)
        {
            return SqlValue.Null;
        }

        string separator = SqlScalarArguments.ToText(arguments[0]);
        StringBuilder joined = new();
        foreach (SqlValue argument in arguments.Skip(1).Where(argument => !argument.IsNull))
        {
            joined.Append(joined.Length > 0 ? separator : string.Empty).Append(SqlScalarArguments.ToText(argument));
        }

        return SqlValue.FromText(joined.ToString());
    }

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new ConcatWsFunction());
}
