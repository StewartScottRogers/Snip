using Snip.Fzf.Options.Typed.Sizes;

namespace Snip.Fzf.Actions.Movement;

/// <summary>The options the movement actions read: <c>--cycle</c>, <c>--layout</c>, <c>--scroll-off</c> and <c>--jump-labels</c>.</summary>
public sealed record FzfMovementSettings
{
    /// <summary>fzf 0.76.0's default <c>--jump-labels</c>.</summary>
    public const string DefaultJumpLabels = "asdfghjklqwertyuiopzxcvbnm1234567890ASDFGHJKLQWERTYUIOPZXCVBNM`~;:,<.>/?'\"!@#$%^&*()[{]}-_=+";

    /// <summary>Gets a value indicating whether <c>up</c> past the last entry and <c>down</c> past the first wrap around (<c>--cycle</c>).</summary>
    public bool Cycle { get; init; }

    /// <summary>Gets the layout; any but <see cref="FzfLayout.Default"/> lists from the top down, turning up and down around.</summary>
    public FzfLayout Layout { get; init; } = FzfLayout.Default;

    /// <summary>Gets how many lines the list keeps between the cursor and its top and bottom edges (<c>--scroll-off</c>, 3 by default).</summary>
    public int ScrollOff { get; init; } = 3;

    /// <summary>Gets the characters <c>jump</c> labels the visible entries with, the first for the entry at the scroll offset (<c>--jump-labels</c>).</summary>
    public string JumpLabels { get; init; } = DefaultJumpLabels;

    /// <summary>Gets a value indicating whether the list runs from the top down (<c>reverse</c> and <c>reverse-list</c>), where fzf turns every vertical move around.</summary>
    public bool ListsTopDown => Layout != FzfLayout.Default;
}
