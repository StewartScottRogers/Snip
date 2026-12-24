using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.DateTime;

/// <summary>
/// A function of a time value and modifiers (<c>lang_datefunc.html</c> section 1), such as <c>date(...)</c>: NULL when
/// they name no time.
/// </summary>
/// <param name="name">The function's name.</param>
/// <param name="clock">The clock <c>now</c> reads outside a statement, and the time zone that is local.</param>
/// <param name="show">The function's value for a time.</param>
internal sealed class SqlTimeFunction(string name, TimeProvider clock, Func<SqlTimeValue, SqlValue> show) : IStatementTimeFunction
{
    private readonly SqlTimeArguments timeArguments = new(clock);

    /// <inheritdoc/>
    public string Name => name;

    /// <inheritdoc/>
    public int ArgumentCount => SqlFunctionRegistry.AnyArgumentCount;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments) => Invoke(arguments, timeArguments.ClockTime);

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments, DateTimeOffset statementTime) =>
        timeArguments.Read(arguments, 0, statementTime) is { } time ? show(time) : SqlValue.Null;

    /// <inheritdoc/>
    public bool ReadsClock(IReadOnlyList<SqlValue> arguments) => timeArguments.ReadsClock(arguments, 0);
}
