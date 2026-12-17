namespace Snip.Eza.Sorting;

/// <summary>Which hidden entries eza lists: <c>-a</c> given no times, once (or <c>-A</c>), or twice.</summary>
public enum DotFileVisibility
{
    /// <summary>Hidden entries are left out (no <c>-a</c>).</summary>
    Hide,

    /// <summary>Hidden entries are listed (<c>-a</c> once, or <c>-A</c>).</summary>
    Show,

    /// <summary>Hidden entries are listed, and so are <c>.</c> and <c>..</c> (<c>-aa</c>).</summary>
    ShowWithDotAndDotDot,
}
