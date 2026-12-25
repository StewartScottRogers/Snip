using System.Diagnostics.CodeAnalysis;

namespace Snip.Eza.Metadata.Reading;

/// <summary>
/// Reads <see cref="EntryMetadata"/> from the real file system: <see cref="WindowsEntryMetadataReader"/> on Windows,
/// the Unix <c>lstat</c> and account database on Linux and macOS (ADR-0064).
/// </summary>
public sealed class SystemEntryMetadataReader : IEntryMetadataReader
{
    private readonly Func<string, EntryMetadata> readForThisPlatform = SelectForThisPlatform();

    /// <inheritdoc/>
    public EntryMetadata Read(string path) => path.Contains('\0')
        ? throw new NulInPathException(OperatingSystem.IsWindows())
        : readForThisPlatform(path);

    // Not measured: coverage is measured on Windows only, where the other platforms' arm cannot run.
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static Func<string, EntryMetadata> SelectForThisPlatform() =>
        OperatingSystem.IsWindows()
            ? WindowsEntryMetadataReader.Read
            : path => UnixEntryMetadataBuilder.Build(UnixFileStatus.Read(path), new UnixAccountNames(), OperatingSystem.IsMacOS());
}
