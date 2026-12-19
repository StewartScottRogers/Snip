namespace Snip.Fzf.Render.Layout;

/// <summary>A section fzf 0.76.0 can draw inline, between the list border's top and bottom (its <c>inlineRole</c>).</summary>
internal enum FzfInlineRole
{
    /// <summary>The <c>--header</c> text.</summary>
    Header,

    /// <summary>The <c>--header-lines</c>.</summary>
    HeaderLines,

    /// <summary>The <c>--footer</c> text.</summary>
    Footer,
}
