using Snip.UnixPaths;

namespace Snip.Gdu.Scanner.Unix;

/// <summary>The seam <see cref="UnixScanFiles"/> reads directories and symbolic links through on Linux and macOS.</summary>
internal interface IUnixDirectoryReader
{
    /// <summary>Reads a directory's entries, each with its <c>lstat</c>.</summary>
    /// <param name="path">The directory's absolute path, as <see cref="PathBytes"/> reads it.</param>
    /// <returns>Its entries, and why there are no more when it could not be read to its end.</returns>
    UnixDirectoryListing Read(string path);

    /// <summary>Reads the text a symbolic link holds.</summary>
    /// <param name="path">The link's absolute path, as <see cref="PathBytes"/> reads it.</param>
    /// <returns>The text, read by <see cref="PathBytes"/>, or <see langword="null"/> when nothing there is a link.</returns>
    string? ReadLinkText(string path);
}
