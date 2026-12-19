using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace Snip.Fzf.Actions.Registry;

/// <summary>
/// Every fzf action the finder can run, by name. It is filled by the action groups an assembly names with
/// <see cref="FzfActionGroupAttribute{TGroup}"/> (<see cref="Discover"/>), or by hand in tests (<see cref="Add"/>).
/// </summary>
public sealed class FzfActionRegistry
{
    private readonly Dictionary<string, IFzfAction> actions = new(StringComparer.Ordinal);

    /// <summary>The registry of every action group in this library.</summary>
    /// <returns>A new registry holding every built-in action.</returns>
    public static FzfActionRegistry BuiltIn() => Discover(typeof(FzfActionRegistry).Assembly);

    /// <summary>
    /// A new registry filled by every action group <paramref name="assembly"/> names with
    /// <see cref="FzfActionGroupAttribute{TGroup}"/>, found by reflection over the assembly's attributes.
    /// </summary>
    /// <param name="assembly">The assembly whose groups to register.</param>
    /// <returns>The registry.</returns>
    /// <exception cref="InvalidOperationException">Two groups add an action of the same name.</exception>
    public static FzfActionRegistry Discover(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        FzfActionRegistry registry = new();
        foreach (FzfActionGroupAttribute attribute in assembly.GetCustomAttributes<FzfActionGroupAttribute>())
        {
            attribute.CreateGroup().Register(registry);
        }

        return registry;
    }

    /// <summary>The names of every action registered, in no particular order.</summary>
    public IReadOnlyCollection<string> Names => actions.Keys;

    /// <summary>Adds <paramref name="action"/> under its name.</summary>
    /// <param name="action">The action.</param>
    /// <exception cref="InvalidOperationException">An action of the same name is already registered.</exception>
    public void Add(IFzfAction action)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (!actions.TryAdd(action.Name, action))
        {
            throw new InvalidOperationException($"The fzf action '{action.Name}' is registered twice.");
        }
    }

    /// <summary>Finds the action named <paramref name="name"/>.</summary>
    /// <param name="name">The action's name in lower case.</param>
    /// <param name="action">The action, when one is registered under the name.</param>
    /// <returns>Whether an action is registered under the name.</returns>
    public bool TryGet(string name, [NotNullWhen(true)] out IFzfAction? action) => actions.TryGetValue(name, out action);
}
