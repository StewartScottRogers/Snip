namespace Snip.Fzf.Actions.Display;

/// <summary>How the list and the header are drawn, which the finder keeps; it redraws them when a setting changes.</summary>
public interface IFzfDisplaySettings
{
    /// <summary>Gets or sets a value indicating whether long lines wrap (<c>--wrap</c>; <c>FZF_WRAP</c> is exported while on).</summary>
    bool IsWrapped { get; set; }

    /// <summary>Gets or sets a value indicating whether wrapping breaks at words (<c>--wrap=word</c>), not at any character; on only while <see cref="IsWrapped"/> is.</summary>
    bool IsWrappedByWord { get; set; }

    /// <summary>Gets or sets a value indicating whether an item with line feeds takes a row per line; fzf starts with it on only under <c>--read0</c> without <c>--no-multi-line</c>.</summary>
    bool IsMultiLine { get; set; }

    /// <summary>Gets or sets a value indicating whether a long line scrolls sideways to show its match (<c>--no-hscroll</c> turns it off).</summary>
    bool IsHorizontallyScrolled { get; set; }

    /// <summary>Gets or sets a value indicating whether <c>--header</c> and the <c>--header-lines</c> are shown.</summary>
    bool IsHeaderShown { get; set; }
}
