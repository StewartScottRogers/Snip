using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Snip.UnixPaths;

namespace Snip.Ripgrep.Printer.Standard;

/// <summary>Finds the absolute path a hyperlink points at, as rg 16.0.0 does for <c>{path}</c>.</summary>
public static class HyperlinkTarget
{
    // The longest path the system resolves; realpath writes no more.
    private const int LongestUnixPath = 4096;

    /// <summary>
    /// The absolute form of a printed path. On Windows it is made absolute against the working directory without touching the
    /// file system (rg's <c>std::path::absolute</c>). Elsewhere it is canonicalized (rg's <c>canonicalize</c>): the path must exist,
    /// and each symbolic link along it is followed.
    /// </summary>
    /// <param name="path">The path as printed.</param>
    /// <param name="isWindows">Whether the process runs on Windows.</param>
    /// <returns>The absolute path, or <see langword="null"/> when a path that is canonicalized does not exist.</returns>
    public static string? Resolve(string path, bool isWindows)
    {
        ArgumentNullException.ThrowIfNull(path);
        string full = PathFiles.FullPath(path);
        return isWindows ? full : CanonicalOnThisSystem(full);
    }

    // Linux and macOS have rg's canonicalize as realpath, which takes and gives a path's bytes. The walk of the links stands in on Windows.
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static string? CanonicalOnThisSystem(string full)
    {
        if (OperatingSystem.IsWindows())
        {
            return Canonical(full);
        }

        byte[] real = new byte[LongestUnixPath];
        return ResolvePath(PathBytes.NullTerminated(full), real) == 0 ? null : PathBytes.TextOf(real.AsSpan(0, Array.IndexOf(real, (byte)0)));
    }

    [DllImport("libc", EntryPoint = "realpath")]
    private static extern nint ResolvePath(byte[] path, [Out] byte[] resolved);

    private static string? Canonical(string full)
    {
        if (!Path.Exists(full))
        {
            return null;
        }

        string resolved = Path.GetPathRoot(full)!;
        foreach (string component in full[resolved.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            string next = Path.Join(resolved, component);
            string? target = new FileInfo(next).ResolveLinkTarget(returnFinalTarget: true)?.FullName;

            // A link's target may itself sit under a link (macOS's /var is /private/var), so it is canonicalized in turn.
            resolved = target is null ? next : Canonical(target)!;
        }

        return resolved;
    }
}
