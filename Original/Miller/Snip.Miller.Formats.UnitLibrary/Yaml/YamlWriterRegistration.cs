using Snip.Miller.Formats.FormatCatalogue;
using Snip.Miller.Formats.Yaml.Output;

namespace Snip.Miller.Formats.Yaml;

/// <summary>Registers YAML output in <see cref="RecordWriterCatalogue"/>.</summary>
internal static class YamlWriterRegistration
{
    /// <summary>Gets the registration.</summary>
    public static RecordWriterRegistration Registration { get; } = new("yaml", settings => new YamlRecordWriter(settings.YamlListWrap));
}
