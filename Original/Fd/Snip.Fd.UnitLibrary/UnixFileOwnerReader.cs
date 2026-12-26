using System.Diagnostics.CodeAnalysis;

namespace Snip.Fd;

/// <summary>
/// Reads the user and group ids that own a file on Linux and macOS, without following a final
/// symbolic link, as fd's <c>--owner</c> reads its walk's metadata. The base class library has no
/// call for them (ADR-0028). Not for Windows, where fd has no <c>--owner</c>.
/// </summary>
// Not measured: coverage is measured on Windows only, where the shim has no lstat.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
internal static class UnixFileOwnerReader
{
    /// <summary>Reads who owns <paramref name="path"/>.</summary>
    /// <param name="path">The entry's full path.</param>
    /// <returns>The user and group ids, or <see langword="null"/> when the entry cannot be read.</returns>
    public static (uint UserId, uint GroupId)? Read(string path) =>
        UnixFdPathStatus.OfEntry(path) is UnixFdPathStatus status ? (status.UserId, status.GroupId) : null;
}
