using System.Diagnostics.CodeAnalysis;

namespace Snip.Eza.Metadata.Reading;

/// <summary>
/// Reads a link's target from the real file system: the resolved path's metadata on Windows, the Unix <c>stat</c> on Linux
/// and macOS.
/// </summary>
// Not measured: its Windows arm needs a symbolic link, which Windows test machines may not create without privileges, and
// the other runs only on Linux and macOS.
[ExcludeFromCodeCoverage(Justification = "Needs symbolic links, or Linux or macOS; coverage is measured on Windows only.")]
public sealed class SystemLinkTargetMetadataReader : ILinkTargetMetadataReader
{
    /// <inheritdoc/>
    public EntryMetadata? Read(string linkPath)
    {
        try
        {
            return OperatingSystem.IsWindows() ? ReadOnWindows(linkPath) : ReadOnUnix(linkPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <inheritdoc/>
    public string? ReadText(string linkPath)
    {
        try
        {
            return new FileInfo(linkPath).LinkTarget;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static EntryMetadata? ReadOnWindows(string linkPath) =>
        new FileInfo(linkPath).ResolveLinkTarget(returnFinalTarget: true) is { } target ? WindowsEntryMetadataReader.Read(target.FullName) : null;

    // Measured: the link's text is followed as a path, so /proc/self/fd/1, whose text is "pipe:[1234]", is broken.
    private static EntryMetadata? ReadOnUnix(string linkPath) => new FileInfo(linkPath).LinkTarget is { } text
        ? UnixEntryMetadataBuilder.Build(UnixFileStatus.ReadTarget(Path.Combine(Path.GetDirectoryName(linkPath) ?? string.Empty, text)), new UnixAccountNames(), OperatingSystem.IsMacOS())
        : null;
}
