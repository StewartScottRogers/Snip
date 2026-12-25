using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Snip.UnixPaths;

namespace Snip.Gdu.Scanner.Unix;

/// <summary>
/// Reads directories and symbolic links on Linux and macOS with each name's bytes as they are, through <see cref="UnixDirectoryStream"/>
/// and <see cref="UnixFiles"/>.
/// </summary>
/// <param name="statuses">Reads each entry's status from the directory it was opened in, so that no path is walked again.</param>
// Not measured: coverage is measured on Windows only, where this cannot run. What it gives is turned into entries by
// UnixScanFiles, which is unit tested on every system; Unix/LibcDirectoryReaderTests run this one elsewhere.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
internal sealed class LibcDirectoryReader(LibcFileStatusReader statuses) : IUnixDirectoryReader
{
    private const int NoSuchFile = 2;

    // A directory's d_type is st_mode's type, 12 bits down.
    private const int TypeShift = 12;

    /// <summary>Makes a reader for this machine.</summary>
    /// <returns>The reader, or <see langword="null"/> on Windows and where <see cref="LibcFileStatusReader"/> has none.</returns>
    public static LibcDirectoryReader? ForThisMachine() =>
        LibcFileStatusReader.ForThisMachine() is { } statuses ? new LibcDirectoryReader(statuses) : null;

    /// <inheritdoc/>
    public UnixDirectoryListing Read(string path)
    {
        using UnixDirectoryStream? stream = UnixDirectoryStream.Open(path, out int error);
        if (stream is null)
        {
            return new UnixDirectoryListing([], ReasonOf(error));
        }

        List<UnixDirectoryEntry> entries = [];
        int descriptor = LibcFileStatusReader.DescriptorOf(stream.Handle);
        while (stream.TryReadNext(out byte[] name, out int type, out error))
        {
            AddEntry(entries, descriptor, name, type);
        }

        return new UnixDirectoryListing(entries, error > 0 ? ReasonOf(error) : null);
    }

    /// <inheritdoc/>
    public string? ReadLinkText(string path) => UnixFiles.ReadLinkText(path);

    // As gdu, an entry gone since it was listed is left out only when the directory did not tell its type.
    private void AddEntry(List<UnixDirectoryEntry> entries, int descriptor, byte[] name, int type)
    {
        UnixFileStatus? status = statuses.ReadBelow(descriptor, name, out int error);
        if (status is not null || error != NoSuchFile || type != 0)
        {
            entries.Add(new UnixDirectoryEntry(PathBytes.TextOf(name.AsSpan(0, name.Length - 1)), (uint)type << TypeShift, status, status is null ? ReasonOf(error) : null));
        }
    }

    // Go words the system's text in lower case.
    private static string ReasonOf(int error)
    {
        string reason = Marshal.GetPInvokeErrorMessage(error);
        return char.ToLowerInvariant(reason[0]) + reason[1..];
    }
}
