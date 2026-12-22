namespace Snip.Gdu.Tui.Widgets;

/// <summary>Splits a formatted size where gdu changes its colour.</summary>
internal static class SizeParts
{
    /// <summary>The number, and the unit with the space before it: <c>5.9</c> and <c> KiB</c>. A block count is all number (<c>6k</c>).</summary>
    /// <param name="size">The formatted size.</param>
    public static (string Number, string Unit) Split(string size)
    {
        int space = size.IndexOf(' ', StringComparison.Ordinal);
        return space < 0 ? (size, string.Empty) : (size[..space], size[space..]);
    }
}
