using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Registry;

/// <summary>
/// A scalar SQL function such as <c>length(x)</c> or <c>substr(x, y, z)</c>: one result from one row's arguments.
/// Each function is its own file and adds itself to <see cref="SqlFunctionRegistry.BuiltIn"/> (see that type).
/// </summary>
public interface IScalarFunction
{
    /// <summary>The function's name, matched without regard to ASCII case.</summary>
    string Name { get; }

    /// <summary>The number of arguments it takes, or <see cref="SqlFunctionRegistry.AnyArgumentCount"/> for any number.</summary>
    int ArgumentCount { get; }

    /// <summary>Computes the function's value.</summary>
    /// <param name="arguments">The evaluated arguments, as many as <see cref="ArgumentCount"/> allows.</param>
    /// <returns>The result.</returns>
    SqlValue Invoke(IReadOnlyList<SqlValue> arguments);
}
