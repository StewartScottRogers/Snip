using System.Diagnostics.CodeAnalysis;
using Snip.UnixPaths;

namespace Snip.Eza.Metadata.Reading;

/// <summary>
/// Reads a link's target from the real file system: through <see cref="WindowsLink"/> on Windows, where a junction and a mounted volume
/// are links too, and the Unix <c>readlink</c> and <c>stat</c> on Linux and macOS, by the path's bytes (<see cref="PathBytes"/>).
/// </summary>
// Not measured: one arm per platform, and coverage is measured on Windows only; WindowsLink is measured.
[ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
public sealed class SystemLinkTargetMetadataReader : ILinkTargetMetadataReader
{
    /// <summary>Reads the target a link stores, as <see cref="ReadText"/> does.</summary>
    /// <param name="linkPath">The link's path.</param>
    /// <returns>The text, which off Windows holds a byte that is not UTF-8 as <see cref="PathBytes"/> does, or <see langword="null"/> when there is no link there or it cannot be read.</returns>
    public static string? TextOf(string linkPath)
    {
        try
        {
            return OperatingSystem.IsWindows() ? WindowsLink.ReadText(linkPath) : UnixFiles.ReadLinkText(linkPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Reads the target a link stores as a path to join and resolve: as <see cref="TextOf"/>, but never with <c>\\?\</c> before a Windows drive.</summary>
    /// <param name="linkPath">The link's path.</param>
    /// <returns>The path, or <see langword="null"/> when there is no link there or it cannot be read.</returns>
    public static string? FollowedTextOf(string linkPath) =>
        TextOf(linkPath) is { } text ? OperatingSystem.IsWindows() ? WindowsLink.WithoutVerbatimPrefix(text) : text : null;

    /// <summary>
    /// Returns whether a path leads to a directory that is there. <see cref="Directory.Exists"/> alone says so of a
    /// Windows junction whose target is gone.
    /// </summary>
    /// <param name="path">The path, of a link or of a directory.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public static bool LeadsToDirectory(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            return TextOf(path) is not null ? WindowsLink.ReadTarget(path) is { Kind: EntryKind.Directory } : Directory.Exists(path);
        }

        return UnixFileStatus.LeadsToDirectory(path);
    }

    /// <inheritdoc/>
    public EntryMetadata? Read(string linkPath)
    {
        try
        {
            return OperatingSystem.IsWindows() ? WindowsLink.ReadTarget(linkPath) : ReadOnUnix(linkPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <inheritdoc/>
    public string? ReadText(string linkPath) => TextOf(linkPath);

    // Measured: the link's text is followed as a path, so /proc/self/fd/1, whose text is "pipe:[1234]", is broken.
    private static EntryMetadata? ReadOnUnix(string linkPath) => UnixFiles.ReadLinkText(linkPath) is { } text
        ? UnixEntryMetadataBuilder.Build(UnixFileStatus.ReadTarget(Path.Combine(Path.GetDirectoryName(linkPath) ?? string.Empty, text)), new UnixAccountNames(), OperatingSystem.IsMacOS())
        : null;
}
