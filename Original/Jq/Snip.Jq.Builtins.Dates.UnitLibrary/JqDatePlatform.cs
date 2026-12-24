namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// The jq-1.8.2 release build whose date answers to give. jq's date builtins are thin wrappers over the C library
/// each build runs on, so the answers differ by platform (ADR-0152, ADR-0211).
/// </summary>
public enum JqDatePlatform
{
    /// <summary>The Windows build, on the Universal C Runtime with jq's bundled <c>strptime</c>: measured.</summary>
    Windows,

    /// <summary>The Linux build, which links glibc statically: measured.</summary>
    Linux,

    /// <summary>The macOS build for Apple silicon, on Apple's Libc: measured.</summary>
    MacOS,

    /// <summary>The macOS build for Intel processors, which refuses NaN where the other takes it as 0: measured under Rosetta.</summary>
    MacOSX64,
}
