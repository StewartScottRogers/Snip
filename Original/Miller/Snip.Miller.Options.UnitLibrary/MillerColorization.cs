namespace Snip.Miller.Options;

/// <summary>When Miller colours its output.</summary>
public enum MillerColorization
{
    /// <summary>Only when standard output is a terminal (the default).</summary>
    Default,

    /// <summary>Never (<c>--no-color</c>, <c>-M</c>).</summary>
    Never,

    /// <summary>Always (<c>--always-color</c>, <c>-C</c>).</summary>
    Always,
}
