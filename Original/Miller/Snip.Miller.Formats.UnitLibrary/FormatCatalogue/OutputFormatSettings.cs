using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Csv;
using Snip.Miller.Formats.Json;
using Snip.Miller.Formats.Markdown;
using Snip.Miller.Formats.Pprint;
using Snip.Miller.Formats.Xtab;

namespace Snip.Miller.Formats.FormatCatalogue;

/// <summary>Every output option a writer the <see cref="RecordWriterCatalogue"/> makes may take; each writer reads only its own format's options.</summary>
public sealed record OutputFormatSettings
{
    /// <summary>Gets the separators every delimited writer takes, and the style of names and values, which the JSON writers take too.</summary>
    public RecordWriterOptions Writer { get; init; } = new();

    /// <summary>Gets the CSV and CSV-lite writers' options; TSV reads its <see cref="CsvWriterOptions.HeaderlessOutput"/> too.</summary>
    public CsvWriterOptions Csv { get; init; } = new();

    /// <summary>Gets the JSON writer's options; JSON Lines reads its <see cref="JsonWriterOptions.QuoteAll"/> only.</summary>
    public JsonWriterOptions Json { get; init; } = new();

    /// <summary>Gets the PPRINT writer's options, barred output among them.</summary>
    public PprintWriterOptions Pprint { get; init; } = new();

    /// <summary>Gets the Markdown writer's options.</summary>
    public MarkdownWriterOptions Markdown { get; init; } = new();

    /// <summary>Gets the XTAB writer's options.</summary>
    public XtabWriterOptions Xtab { get; init; } = new();

    /// <summary>Gets a value indicating whether YAML output is one list of records (<c>--yarray</c>, the default) rather than one document each.</summary>
    public bool YamlListWrap { get; init; } = true;

    /// <summary>Gets whether the JSON input held a top-level array, as the reader's <see cref="InputFormatSettings.JsonList"/> marks it; give both the same instance.</summary>
    public JsonListInput JsonList { get; init; } = new();
}
