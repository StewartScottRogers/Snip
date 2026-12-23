using Snip.Miller.Formats.FormatCatalogue;

namespace Snip.Miller.Formats.Recutils;

/// <summary>Registers recutils input in <see cref="RecordReaderCatalogue"/>; its reader is not ported yet.</summary>
internal static class RecutilsReaderRegistration
{
    /// <summary>Gets the registration.</summary>
    public static RecordReaderRegistration Registration { get; } = new("recutils", null);
}
