using Snip.Miller.Formats.FormatCatalogue;

namespace Snip.Miller.Formats.Dkvpx;

/// <summary>Registers DKVPX output in <see cref="RecordWriterCatalogue"/>; its writer is not ported yet.</summary>
internal static class DkvpxWriterRegistration
{
    /// <summary>Gets the registration.</summary>
    public static RecordWriterRegistration Registration { get; } = new("dkvpx", null);
}
