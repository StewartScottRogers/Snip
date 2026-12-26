using Snip.Miller.Formats.FormatCatalogue;
using Snip.Miller.Formats.Yaml.Input;

namespace Snip.Miller.Formats.Yaml;

/// <summary>Registers YAML input in <see cref="RecordReaderCatalogue"/>.</summary>
internal static class YamlReaderRegistration
{
    /// <summary>Gets the registration.</summary>
    public static RecordReaderRegistration Registration { get; } = new("yaml", settings => new YamlRecordReader(settings.Reader.RecordsPerBatch));
}
