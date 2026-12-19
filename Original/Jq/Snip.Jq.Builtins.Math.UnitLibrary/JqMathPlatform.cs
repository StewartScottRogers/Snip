namespace Snip.Jq.Builtins.Math;

/// <summary>
/// The platform whose jq-1.8.2 build the math builtins follow: the C library jq links decides which libm functions
/// exist, what <c>gamma</c> means, the exponent <c>frexp</c> gives an infinity and how wide <c>scalbln</c>'s
/// <c>long</c> is.
/// </summary>
public enum JqMathPlatform
{
    /// <summary>jq-windows-amd64: no <c>exp10</c>, <c>gamma</c>, <c>significand</c>, <c>lgamma_r</c>, <c>drem</c> or <c>scalb</c>.</summary>
    Windows,

    /// <summary>jq-linux-amd64, glibc: <c>gamma</c> is <c>lgamma</c>.</summary>
    Linux,

    /// <summary>jq-macos: <c>gamma</c> is <c>tgamma</c>.</summary>
    MacOS,
}
