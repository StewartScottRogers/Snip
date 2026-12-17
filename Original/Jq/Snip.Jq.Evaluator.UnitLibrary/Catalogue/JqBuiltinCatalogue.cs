namespace Snip.Jq.Evaluator.Catalogue;

/// <summary>
/// The builtins a host makes available to programs, found by name and arity. A later registration of the same name
/// and arity replaces the earlier one.
/// </summary>
public sealed class JqBuiltinCatalogue
{
    private readonly Dictionary<(string Name, int Arity), IJqBuiltin> builtins = [];

    /// <summary>
    /// Adds a builtin, replacing any already registered with its name and arity.
    /// </summary>
    /// <param name="builtin">The builtin.</param>
    public void Register(IJqBuiltin builtin)
    {
        ArgumentNullException.ThrowIfNull(builtin);
        builtins[(builtin.Name, builtin.Arity)] = builtin;
    }

    /// <summary>
    /// Finds the builtin registered with a name and arity.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="arity">The number of arguments.</param>
    /// <param name="builtin">The builtin, when one is registered.</param>
    /// <returns>Whether one is registered.</returns>
    public bool TryFind(string name, int arity, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out IJqBuiltin? builtin)
    {
        return builtins.TryGetValue((name, arity), out builtin);
    }
}
