using Snip.Miller.Formats.FormatCatalogue;

namespace Snip.Miller.Formats.Gen;

/// <summary>Registers the <c>gen</c> pseudo-format in <see cref="RecordReaderCatalogue"/>; it is an input format only.</summary>
internal static class GenReaderRegistration
{
    /// <summary>Gets the registration.</summary>
    public static RecordReaderRegistration Registration { get; } =
        new(GenRecordReader.FormatName, settings => new GenRecordReader(settings.Gen, settings.Reader.LeadingZeroIsOctal));
}
