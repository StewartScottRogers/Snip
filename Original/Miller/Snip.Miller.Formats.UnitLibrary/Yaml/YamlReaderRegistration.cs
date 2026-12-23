using Snip.Miller.Formats.FormatCatalogue;

namespace Snip.Miller.Formats.Yaml;

/// <summary>Registers YAML input in <see cref="RecordReaderCatalogue"/>; its reader is not ported yet.</summary>
internal static class YamlReaderRegistration
{
    /// <summary>Gets the registration.</summary>
    public static RecordReaderRegistration Registration { get; } = new("yaml", null);
}
