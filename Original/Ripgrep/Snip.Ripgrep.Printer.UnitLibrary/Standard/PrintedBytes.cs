using System.Diagnostics.CodeAnalysis;
using System.Text;
using Snip.UnixPaths;

namespace Snip.Ripgrep.Printer.Standard;

/// <summary>The bytes rg prints for a path.</summary>
internal static class PrintedBytes
{
    /// <summary>
    /// Gives a path's own bytes: off Windows those <see cref="PathBytes"/> holds, so a name that is not UTF-8 is never printed as the
    /// name of another file (ADR-0473).
    /// </summary>
    /// <param name="path">The path.</param>
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    public static byte[] Of(string path) => OperatingSystem.IsWindows() ? Encoding.UTF8.GetBytes(path) : PathBytes.Of(path);
}
