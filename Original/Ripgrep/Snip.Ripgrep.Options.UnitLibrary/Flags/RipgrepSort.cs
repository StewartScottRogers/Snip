namespace Snip.Ripgrep.Options.Flags;

/// <summary>The sort <c>--sort</c> or <c>--sortr</c> asked for.</summary>
/// <param name="Key">What to sort by.</param>
/// <param name="Reverse">Whether the order is reversed (<c>--sortr</c>).</param>
public sealed record RipgrepSort(RipgrepSortKey Key, bool Reverse);
