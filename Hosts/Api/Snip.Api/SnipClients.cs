using Snip.Composition;

namespace Snip.Api;

/// <summary>Creates <see cref="SnipClient"/> instances.</summary>
public static class SnipClients
{
    /// <summary>Creates a client that runs every Snip command.</summary>
    /// <returns>The client.</returns>
    public static SnipClient CreateDefault() => new(CommandCatalogue.All);
}
