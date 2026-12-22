namespace Snip.Fzf.Process.Running;

/// <summary>Where a child's standard output or standard error goes.</summary>
public enum FzfOutputMode
{
    /// <summary>Read in full and returned in the <see cref="FzfProcessResult"/>.</summary>
    Capture,

    /// <summary>Handed to <see cref="FzfProcessRequest.StandardOutputReader"/> as it arrives (standard output only).</summary>
    Stream,

    /// <summary>The finder's own stream, redirected or not, as <c>become</c> gives it.</summary>
    Inherit,

    /// <summary>The finder's own stream, or the terminal when that is redirected, as <c>execute</c> gives it.</summary>
    InheritOrTerminal,

    /// <summary>Thrown away.</summary>
    Discard,

    /// <summary>Joined into standard output, as a preview's standard error is (standard error only).</summary>
    MergeIntoStandardOutput,
}
