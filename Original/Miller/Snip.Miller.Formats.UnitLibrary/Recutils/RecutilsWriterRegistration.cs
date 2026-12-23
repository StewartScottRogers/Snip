using Snip.Miller.Formats.FormatCatalogue;

namespace Snip.Miller.Formats.Recutils;

/// <summary>Registers recutils output in <see cref="RecordWriterCatalogue"/>; its writer is not ported yet.</summary>
internal static class RecutilsWriterRegistration
{
    /// <summary>Gets the registration.</summary>
    public static RecordWriterRegistration Registration { get; } = new("recutils", null);
}
