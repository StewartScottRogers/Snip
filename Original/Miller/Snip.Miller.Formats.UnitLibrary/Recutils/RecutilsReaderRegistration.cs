using Snip.Miller.Formats.FormatCatalogue;

namespace Snip.Miller.Formats.Recutils;

/// <summary>Registers recutils input, read by <see cref="RecutilsRecordReader"/>, in <see cref="RecordReaderCatalogue"/>.</summary>
internal static class RecutilsReaderRegistration
{
    /// <summary>Gets the registration.</summary>
    public static RecordReaderRegistration Registration { get; } = new("recutils", settings => new RecutilsRecordReader(settings.Reader, settings.RecutilsArrays));
}
