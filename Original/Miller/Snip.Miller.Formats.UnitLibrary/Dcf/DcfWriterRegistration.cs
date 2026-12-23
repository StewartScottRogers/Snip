using Snip.Miller.Formats.FormatCatalogue;

namespace Snip.Miller.Formats.Dcf;

/// <summary>Registers DCF output in <see cref="RecordWriterCatalogue"/>; its writer is not ported yet.</summary>
internal static class DcfWriterRegistration
{
    /// <summary>Gets the registration.</summary>
    public static RecordWriterRegistration Registration { get; } = new("dcf", null);
}
