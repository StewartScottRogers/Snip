using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Registry;

/// <summary>
/// A scalar function that reads the statement's time: "The 'now' argument to date and time functions always returns
/// exactly the same value for multiple invocations within the same sqlite3_step() call" (<c>lang_datefunc.html</c>
/// section 2). It may also be called as <c>name(*)</c>, which is <c>name()</c> (observed, sqlite3 3.50.4).
/// <see cref="IScalarFunction.Invoke"/> reads the function's own clock.
/// </summary>
public interface IStatementTimeFunction : IScalarFunction
{
    /// <summary>Computes the function's value within a statement.</summary>
    /// <param name="arguments">The evaluated arguments, as many as <see cref="IScalarFunction.ArgumentCount"/> allows.</param>
    /// <param name="statementTime">The one instant every <c>now</c> of the statement is.</param>
    /// <returns>The result.</returns>
    SqlValue Invoke(IReadOnlyList<SqlValue> arguments, DateTimeOffset statementTime);

    /// <summary>Whether a call reads the statement's time or the local time zone, so that its value may differ another time.</summary>
    /// <param name="arguments">The evaluated arguments.</param>
    /// <returns>False when the arguments alone decide the value.</returns>
    bool ReadsClock(IReadOnlyList<SqlValue> arguments);
}
