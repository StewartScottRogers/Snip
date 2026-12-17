namespace Snip.Bat.Options;

/// <summary>The shell --completion prints a completion script for.</summary>
public enum BatCompletionShell
{
    /// <summary>bash.</summary>
    Bash,
    /// <summary>fish.</summary>
    Fish,
    /// <summary>PowerShell (ps1).</summary>
    PowerShell,
    /// <summary>zsh.</summary>
    Zsh,
}
