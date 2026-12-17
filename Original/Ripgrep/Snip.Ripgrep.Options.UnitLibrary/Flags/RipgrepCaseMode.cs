namespace Snip.Ripgrep.Options.Flags;

/// <summary>How ripgrep matches letter case, set by the last of <c>-s</c>, <c>-i</c> and <c>-S</c>.</summary>
public enum RipgrepCaseMode
{
    /// <summary><c>-s/--case-sensitive</c>, the default: case matters.</summary>
    Sensitive,

    /// <summary><c>-i/--ignore-case</c>: case is ignored.</summary>
    Insensitive,

    /// <summary><c>-S/--smart-case</c>: case is ignored unless the pattern holds an upper-case letter.</summary>
    Smart,
}
