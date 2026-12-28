using Snip.Miller.Formats.FormatCatalogue;

namespace Snip.Miller.Formats.Recutils;

/// <summary>Registers recutils output, written by <see cref="RecutilsRecordWriter"/>, in <see cref="RecordWriterCatalogue"/>.</summary>
internal static class RecutilsWriterRegistration
{
    /// <summary>Gets the registration.</summary>
    public static RecordWriterRegistration Registration { get; } = new("recutils", settings => new RecutilsRecordWriter(settings.Writer));
}
