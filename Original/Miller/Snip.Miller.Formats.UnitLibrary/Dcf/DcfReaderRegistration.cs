using Snip.Miller.Formats.FormatCatalogue;

namespace Snip.Miller.Formats.Dcf;

/// <summary>Registers DCF input, read by <see cref="DcfRecordReader"/>, in <see cref="RecordReaderCatalogue"/>.</summary>
internal static class DcfReaderRegistration
{
    /// <summary>Gets the registration.</summary>
    public static RecordReaderRegistration Registration { get; } = new("dcf", settings => new DcfRecordReader(settings.Reader));
}
