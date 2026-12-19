namespace Snip.Fzf.Actions.Registry;

/// <summary>
/// The finder's services as the actions see them, one per type. Each action group defines the small service
/// interfaces it needs in its own folder (a query service, a page-size service), and the finder provides an
/// implementation of each, so no group edits a shared interface.
/// </summary>
public sealed class FzfActionContext
{
    private readonly Dictionary<Type, object> services = [];

    /// <summary>Provides <paramref name="service"/> as the <typeparamref name="TService"/>, replacing an earlier one.</summary>
    /// <typeparam name="TService">The type actions ask for, usually a group's service interface.</typeparam>
    /// <param name="service">The service.</param>
    public void Provide<TService>(TService service)
        where TService : class
    {
        ArgumentNullException.ThrowIfNull(service);
        services[typeof(TService)] = service;
    }

    /// <summary>The service provided as <typeparamref name="TService"/>.</summary>
    /// <typeparam name="TService">The type the service was provided as.</typeparam>
    /// <returns>The service.</returns>
    /// <exception cref="InvalidOperationException">No service was provided as <typeparamref name="TService"/>.</exception>
    public TService Get<TService>()
        where TService : class =>
        services.TryGetValue(typeof(TService), out object? service)
            ? (TService)service
            : throw new InvalidOperationException(
                $"The fzf action context has no {typeof(TService).FullName}: the finder must provide one before running an action that needs it.");
}
