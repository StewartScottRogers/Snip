using Snip.Miller.Formats.FormatCatalogue;

namespace Snip.Miller.Formats.Yaml;

/// <summary>Registers YAML output in <see cref="RecordWriterCatalogue"/>; its writer is not ported yet.</summary>
internal static class YamlWriterRegistration
{
    /// <summary>Gets the registration.</summary>
    public static RecordWriterRegistration Registration { get; } = new("yaml", null);
}
