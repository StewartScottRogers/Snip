namespace Snip.Fzf.Process.Running;

/// <summary>The kind of shell fzf recognises from the shell program's file name; it decides the quoting and the default arguments.</summary>
public enum FzfShellKind
{
    /// <summary>Any shell fzf does not recognise: POSIX single quotes, <c>-c</c>.</summary>
    Posix,

    /// <summary><c>fish</c> on Unix: single quotes with <c>\'</c> and <c>\\</c> escapes.</summary>
    Fish,

    /// <summary><c>nu</c> (Nushell): double quotes with <c>\"</c> and <c>\\</c> escapes.</summary>
    Nushell,

    /// <summary><c>cmd</c> on Windows: <c>/s/c "command"</c> and <c>^</c> escapes.</summary>
    Cmd,

    /// <summary><c>powershell</c> (Windows PowerShell): <c>-NoProfile -Command</c> and single quotes.</summary>
    WindowsPowerShell,

    /// <summary><c>pwsh</c> (PowerShell 7 and later): <c>-NoProfile -Command</c>, single quotes, its own process group.</summary>
    Pwsh,
}
