using Snip.Miller.Formats.FormatCatalogue;

namespace Snip.Miller.Formats.Dcf;

/// <summary>Registers DCF input in <see cref="RecordReaderCatalogue"/>; its reader is not ported yet.</summary>
internal static class DcfReaderRegistration
{
    /// <summary>Gets the registration.</summary>
    public static RecordReaderRegistration Registration { get; } = new("dcf", null);
}
