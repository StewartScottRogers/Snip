using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.DateTime;

/// <summary>
/// <c>strftime(format, time-value, modifier, ...)</c> (<c>lang_datefunc.html</c> section 1): the format with each
/// <c>%</c> substitution (<see cref="SqlTimeSubstitutions"/>) replaced. "If an undefined or unsupported substitution is
/// seen, the result is NULL", as it is for a <c>%</c> at the end, for no arguments and for a NULL format (observed,
/// sqlite3 3.50.4).
/// </summary>
/// <param name="clock">The clock <c>now</c> reads outside a statement, and the time zone that is local.</param>
internal sealed class StrftimeFunction(TimeProvider clock) : IStatementTimeFunction
{
    private readonly SqlTimeArguments timeArguments = new(clock);

    /// <inheritdoc/>
    public string Name => "strftime";

    /// <inheritdoc/>
    public int ArgumentCount => SqlFunctionRegistry.AnyArgumentCount;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments) => Invoke(arguments, timeArguments.ClockTime);

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments, DateTimeOffset statementTime)
    {
        if (arguments.Count == 0 || arguments[0].IsNull)
        {
            return SqlValue.Null;
        }

        return timeArguments.Read(arguments, 1, statementTime) is { } time && Substitute(SqlTimeArguments.TextOf(arguments[0]), time) is { } text
            ? SqlValue.FromText(text)
            : SqlValue.Null;
    }

    /// <inheritdoc/>
    public bool ReadsClock(IReadOnlyList<SqlValue> arguments) =>
        arguments.Count > 0 && !arguments[0].IsNull && timeArguments.ReadsClock(arguments, 1);

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new StrftimeFunction(TimeProvider.System));

    private static string? Substitute(string format, SqlTimeValue time)
    {
        StringBuilder text = new();
        for (int index = 0; index < format.Length; index++)
        {
            if (format[index] != '%')
            {
                text.Append(format[index]);
                continue;
            }

            index++;
            if (index == format.Length || SqlTimeSubstitutions.Find(format[index]) is not { } substitution)
            {
                return null;
            }

            text.Append(substitution(time));
        }

        return text.ToString();
    }
}
