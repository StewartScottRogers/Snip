using System.Diagnostics.CodeAnalysis;

namespace Snip.Eza.Metadata.Reading;

/// <summary>Reads extended attributes from the real file system: the C library's on Linux and macOS, none on Windows.</summary>
[ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
public sealed class SystemExtendedAttributeReader : IExtendedAttributeReader
{
    /// <inheritdoc/>
    public IReadOnlyList<ExtendedAttribute> Read(string path, bool followLink) =>
        OperatingSystem.IsWindows() ? [] : UnixExtendedAttributes.Read(path, followLink);
}
