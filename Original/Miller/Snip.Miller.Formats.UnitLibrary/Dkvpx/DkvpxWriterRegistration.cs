using Snip.Miller.Formats.FormatCatalogue;

namespace Snip.Miller.Formats.Dkvpx;

/// <summary>Registers DKVPX output in <see cref="RecordWriterCatalogue"/>.</summary>
internal static class DkvpxWriterRegistration
{
    /// <summary>Gets the registration.</summary>
    public static RecordWriterRegistration Registration { get; } = new("dkvpx", settings => new DkvpxRecordWriter(settings.Writer));
}
