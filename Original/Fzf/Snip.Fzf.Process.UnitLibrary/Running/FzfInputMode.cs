namespace Snip.Fzf.Process.Running;

/// <summary>What a child reads as its standard input.</summary>
public enum FzfInputMode
{
    /// <summary>Nothing: the null device, as for a preview, <c>transform</c> or <c>reload</c>.</summary>
    None,

    /// <summary>The finder's own standard input, wherever it comes from.</summary>
    Inherit,

    /// <summary>The terminal, even when the finder's own standard input is redirected, as for <c>execute</c> and <c>become</c>; the finder's own when there is no terminal.</summary>
    Terminal,

    /// <summary>The bytes in <see cref="FzfProcessRequest.StandardInput"/>, then end of file.</summary>
    Bytes,
}
