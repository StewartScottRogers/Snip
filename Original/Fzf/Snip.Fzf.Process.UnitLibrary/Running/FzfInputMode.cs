namespace Snip.Fzf.Process.Running;

/// <summary>What a child reads as its standard input.</summary>
public enum FzfInputMode
{
    /// <summary>Nothing: the null device, as for a preview, <c>transform</c> or <c>reload</c>.</summary>
    None,

    /// <summary>The finder's standard input (the terminal), as for <c>execute</c> and <c>become</c>.</summary>
    Inherit,

    /// <summary>The bytes in <see cref="FzfProcessRequest.StandardInput"/>, then end of file.</summary>
    Bytes,
}
