namespace Snip.Fzf.Options;

/// <summary>The shell whose integration script <c>--bash</c>, <c>--zsh</c>, <c>--fish</c> or <c>--nushell</c> asks for.</summary>
public enum FzfShellIntegration
{
    /// <summary>No script was asked for.</summary>
    None,

    /// <summary><c>--bash</c>.</summary>
    Bash,

    /// <summary><c>--zsh</c>.</summary>
    Zsh,

    /// <summary><c>--fish</c>.</summary>
    Fish,

    /// <summary><c>--nushell</c>.</summary>
    Nushell,
}
