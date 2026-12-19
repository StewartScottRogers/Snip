namespace Snip.Fzf.Session.Selection;

/// <summary>
/// Whether the cursor follows an item when the results change, as fzf 0.76.0's <c>trackOption</c>
/// (<c>src/options.go</c>): off, on for whatever item the cursor is on (<c>--track</c>), or on for one item
/// (<c>track-current</c>) until that item leaves the results.
/// </summary>
/// <param name="IsEnabled">Whether the cursor follows an item.</param>
/// <param name="ItemIndex">The item <c>track-current</c> follows; <see langword="null"/> for <c>--track</c>.</param>
public readonly record struct FzfTracking(bool IsEnabled, int? ItemIndex)
{
    /// <summary>Gets tracking that is off.</summary>
    public static FzfTracking Disabled => default;

    /// <summary>Gets <c>--track</c>: the cursor follows whatever item it is on.</summary>
    public static FzfTracking Global => new(true, null);

    /// <summary>Gets a value indicating whether tracking is off.</summary>
    public bool IsDisabled => !IsEnabled;

    /// <summary>Gets a value indicating whether this is <c>--track</c>.</summary>
    public bool IsGlobal => IsEnabled && ItemIndex is null;

    /// <summary>Gets a value indicating whether this is <c>track-current</c>, following one item.</summary>
    public bool IsCurrent => IsEnabled && ItemIndex is not null;

    /// <summary>Follows one item (<c>track-current</c>); with no item under the cursor fzf's index is its minimum, which is <see cref="Global"/>.</summary>
    /// <param name="itemIndex">The item's index, or <see langword="null"/> when the list is empty.</param>
    /// <returns>The tracking.</returns>
    public static FzfTracking Current(int? itemIndex) => new(true, itemIndex);
}
