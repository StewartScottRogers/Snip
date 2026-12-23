namespace Snip.Ripgrep.Options.Flags;

/// <summary>The value of <c>--generate</c>.</summary>
public enum RipgrepGenerateKind
{
    /// <summary><c>man</c>: the man page.</summary>
    Man,

    /// <summary><c>complete-bash</c>.</summary>
    CompleteBash,

    /// <summary><c>complete-zsh</c>.</summary>
    CompleteZsh,

    /// <summary><c>complete-fish</c>.</summary>
    CompleteFish,

    /// <summary><c>complete-powershell</c>.</summary>
    CompletePowerShell,

    /// <summary><c>complete-nushell</c>.</summary>
    CompleteNushell,
}
