using Snip.Miller.Formats.FormatCatalogue;

namespace Snip.Miller.Formats.Dkvpx;

/// <summary>Registers DKVPX input in <see cref="RecordReaderCatalogue"/>.</summary>
internal static class DkvpxReaderRegistration
{
    /// <summary>Gets the registration.</summary>
    public static RecordReaderRegistration Registration { get; } = new("dkvpx", settings => new DkvpxRecordReader(settings.Reader));
}
