using System.Diagnostics.CodeAnalysis;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Registry;

/// <summary>
/// Finds scalar and aggregate functions by name (without regard to ASCII case) and argument count. A function taking a
/// fixed count is preferred to one of the same name taking any count.
/// </summary>
/// <remarks>
/// Functions register themselves, so no central list is edited when one is added (ADR-0160): each function's file holds
/// a <c>[ModuleInitializer]</c> method that calls <see cref="BuiltIn"/>'s <see cref="Add(IScalarFunction)"/> or
/// <see cref="Add(IAggregateFunction)"/>. The runtime runs every module initializer of an assembly before any of its code,
/// which needs no reflection and works under Native AOT.
/// </remarks>
public sealed class SqlFunctionRegistry
{
    /// <summary>The <c>ArgumentCount</c> of a function that takes any number of arguments.</summary>
    public const int AnyArgumentCount = -1;

    private readonly Lock gate = new();
    private readonly Dictionary<(string Name, int ArgumentCount), IScalarFunction> scalars = [];
    private readonly Dictionary<(string Name, int ArgumentCount), IAggregateFunction> aggregates = [];

    /// <summary>The registry every built-in function adds itself to.</summary>
    public static SqlFunctionRegistry BuiltIn { get; } = new();

    /// <summary>Adds a scalar function.</summary>
    /// <param name="function">The function.</param>
    /// <exception cref="InvalidOperationException">A scalar function with that name and argument count is already added.</exception>
    public void Add(IScalarFunction function)
    {
        ArgumentNullException.ThrowIfNull(function);
        AddTo(scalars, function.Name, function.ArgumentCount, function, "scalar");
    }

    /// <summary>Adds an aggregate function.</summary>
    /// <param name="function">The function.</param>
    /// <exception cref="InvalidOperationException">An aggregate function with that name and argument count is already added.</exception>
    public void Add(IAggregateFunction function)
    {
        ArgumentNullException.ThrowIfNull(function);
        AddTo(aggregates, function.Name, function.ArgumentCount, function, "aggregate");
    }

    /// <summary>Finds the scalar function for a call.</summary>
    /// <param name="name">The name called, in any ASCII case.</param>
    /// <param name="argumentCount">The number of arguments in the call.</param>
    /// <param name="function">The function found, or <see langword="null"/>.</param>
    /// <returns>True when one takes that many arguments.</returns>
    public bool TryFindScalar(string name, int argumentCount, [NotNullWhen(true)] out IScalarFunction? function) =>
        TryFind(scalars, name, argumentCount, out function);

    /// <summary>
    /// Finds the scalar function for a call that may be written <c>name(*)</c>: of the scalar functions, only an
    /// <see cref="IStatementTimeFunction"/> that takes no arguments is found for that.
    /// </summary>
    /// <param name="name">The name called, in any ASCII case.</param>
    /// <param name="argumentCount">The number of arguments in the call, 0 for <c>name(*)</c>.</param>
    /// <param name="isStar">True for <c>name(*)</c>.</param>
    /// <param name="function">The function found, or <see langword="null"/>.</param>
    /// <returns>True when one can be called so.</returns>
    public bool TryFindScalar(string name, int argumentCount, bool isStar, [NotNullWhen(true)] out IScalarFunction? function)
    {
        TryFindScalar(name, argumentCount, out function);
        function = isStar ? function as IStatementTimeFunction : function;
        return function is not null;
    }

    /// <summary>Finds the aggregate function for a call.</summary>
    /// <param name="name">The name called, in any ASCII case.</param>
    /// <param name="argumentCount">The number of arguments in the call.</param>
    /// <param name="function">The function found, or <see langword="null"/>.</param>
    /// <returns>True when one takes that many arguments.</returns>
    public bool TryFindAggregate(string name, int argumentCount, [NotNullWhen(true)] out IAggregateFunction? function) =>
        TryFind(aggregates, name, argumentCount, out function);

    /// <summary>
    /// True when any scalar or aggregate function has <paramref name="name"/>, whatever its argument count, so a caller
    /// can tell a wrong argument count from an unknown name.
    /// </summary>
    /// <param name="name">The name, in any ASCII case.</param>
    /// <returns>True when the name is known.</returns>
    public bool HasName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        string key = SqlAsciiCase.ToLower(name);
        lock (gate)
        {
            return scalars.Keys.Any(entry => entry.Name == key) || aggregates.Keys.Any(entry => entry.Name == key);
        }
    }

    private void AddTo<TFunction>(Dictionary<(string, int), TFunction> functions, string name, int argumentCount, TFunction function, string kind)
    {
        ArgumentNullException.ThrowIfNull(name);
        lock (gate)
        {
            if (!functions.TryAdd((SqlAsciiCase.ToLower(name), argumentCount), function))
            {
                throw new InvalidOperationException($"A {kind} function {name} taking {argumentCount} arguments is already registered.");
            }
        }
    }

    private bool TryFind<TFunction>(Dictionary<(string, int), TFunction> functions, string name, int argumentCount, [NotNullWhen(true)] out TFunction? function)
        where TFunction : class
    {
        ArgumentNullException.ThrowIfNull(name);
        string key = SqlAsciiCase.ToLower(name);
        lock (gate)
        {
            return functions.TryGetValue((key, argumentCount), out function)
                || functions.TryGetValue((key, AnyArgumentCount), out function);
        }
    }
}
