namespace Snip.Eza.Render.Colours.Theme;

/// <summary>The classes of regular file eza colours by name or extension, each with its <c>eza_colors(5)</c> key.</summary>
public enum FileClass
{
    /// <summary>An image (key <c>im</c>).</summary>
    Image,

    /// <summary>A video (key <c>vi</c>).</summary>
    Video,

    /// <summary>Lossy music (key <c>mu</c>).</summary>
    Music,

    /// <summary>Lossless music (key <c>lo</c>).</summary>
    Lossless,

    /// <summary>A key, certificate, signature or checksum (key <c>cr</c>).</summary>
    Crypto,

    /// <summary>An office or PDF document (key <c>do</c>).</summary>
    Document,

    /// <summary>An archive or compressed file (key <c>co</c>).</summary>
    Compressed,

    /// <summary>A temporary or backup file (key <c>tm</c>).</summary>
    Temp,

    /// <summary>A compilation artefact (key <c>cm</c>).</summary>
    Compiled,

    /// <summary>A file that builds a project, or a README (key <c>bu</c>).</summary>
    Build,

    /// <summary>Source code (key <c>sc</c>).</summary>
    Source,
}
