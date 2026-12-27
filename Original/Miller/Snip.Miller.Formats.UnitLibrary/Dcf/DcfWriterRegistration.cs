using Snip.Miller.Formats.FormatCatalogue;

namespace Snip.Miller.Formats.Dcf;

/// <summary>Registers DCF output, written by <see cref="DcfRecordWriter"/>, in <see cref="RecordWriterCatalogue"/>.</summary>
internal static class DcfWriterRegistration
{
    /// <summary>Gets the registration.</summary>
    public static RecordWriterRegistration Registration { get; } = new("dcf", settings => new DcfRecordWriter(settings.Writer));
}
