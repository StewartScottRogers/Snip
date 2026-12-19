namespace Snip.Fzf.Options.Typed.Info;

/// <summary>Where fzf 0.76.0 shows its match counter (<c>infoStyle</c>).</summary>
public enum FzfInfoPlacement
{
    /// <summary><c>default</c>: on its own line below the query.</summary>
    Default,

    /// <summary><c>right</c>: on its own line, aligned right.</summary>
    Right,

    /// <summary><c>inline</c>: on the query line, after the query.</summary>
    Inline,

    /// <summary><c>inline-right</c>: on the query line, aligned right.</summary>
    InlineRight,

    /// <summary><c>hidden</c>: not shown.</summary>
    Hidden,
}
