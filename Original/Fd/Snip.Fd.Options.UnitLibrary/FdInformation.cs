namespace Snip.Fd.Options;

/// <summary>What fd prints instead of searching.</summary>
public enum FdInformation
{
    /// <summary><c>-h</c>: the summary of the options.</summary>
    ShortHelp,

    /// <summary><c>--help</c>: every option, described in full.</summary>
    LongHelp,

    /// <summary><c>-V</c>/<c>--version</c>: fd's name and version.</summary>
    Version,
}
