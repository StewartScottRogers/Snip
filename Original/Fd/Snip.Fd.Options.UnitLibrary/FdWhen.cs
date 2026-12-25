namespace Snip.Fd.Options;

/// <summary>When fd does something an option asks for: the values <c>auto</c>, <c>always</c> and <c>never</c>.</summary>
public enum FdWhen
{
    /// <summary>fd decides from the rest of the command line.</summary>
    Auto,

    /// <summary>In every case.</summary>
    Always,

    /// <summary>In no case.</summary>
    Never,
}
