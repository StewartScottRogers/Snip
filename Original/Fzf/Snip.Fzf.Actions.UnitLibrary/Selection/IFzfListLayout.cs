using Snip.Fzf.Options.Typed.Sizes;

namespace Snip.Fzf.Actions.Selection;

/// <summary>The list's <c>--layout</c>, which decides whether <c>toggle-in</c> and <c>toggle-out</c> move down or up.</summary>
public interface IFzfListLayout
{
    /// <summary>Gets the layout.</summary>
    FzfLayout Layout { get; }
}
