namespace Snip.Fzf.Process.Running;

/// <summary>The operating system family whose rules fzf follows to start a child process.</summary>
public enum FzfPlatform
{
    /// <summary>Linux, macOS and the other Unix systems: <c>$SHELL -c</c>, process groups, POSIX quoting.</summary>
    Unix,

    /// <summary>Windows: <c>cmd /s/c</c> by default, PowerShell and Nushell recognised by name.</summary>
    Windows,
}
