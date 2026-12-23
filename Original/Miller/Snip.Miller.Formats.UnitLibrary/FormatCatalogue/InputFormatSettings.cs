using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Csv;
using Snip.Miller.Formats.FixedWidth;
using Snip.Miller.Formats.Gen;
using Snip.Miller.Formats.Json;
using Snip.Miller.Formats.Pprint;
using Snip.Miller.Formats.Tsv;

namespace Snip.Miller.Formats.FormatCatalogue;

/// <summary>Every input option a reader the <see cref="RecordReaderCatalogue"/> makes may take; each reader reads only its own format's options.</summary>
public sealed record InputFormatSettings
{
    /// <summary>Gets the separators, comment handling and type inference every line-oriented reader takes.</summary>
    public RecordReaderOptions Reader { get; init; } = new();

    /// <summary>Gets the CSV and CSV-lite readers' header, ragged and quote options.</summary>
    public CsvReaderOptions Csv { get; init; } = new();

    /// <summary>Gets the TSV reader's header and ragged options.</summary>
    public TsvInputOptions Tsv { get; init; } = new();

    /// <summary>Gets the PPRINT and Markdown readers' header and ragged options.</summary>
    public TableReaderOptions Table { get; init; } = new();

    /// <summary>Gets a value indicating whether PPRINT input is a barred table (<c>--barred-input</c>).</summary>
    public bool BarredPprintInput { get; init; }

    /// <summary>Gets the columns of fixed-width PPRINT input (<c>--fixed</c>, <c>--fw</c>), or <see langword="null"/> to read plain PPRINT; give the readers of all of a run's inputs the same instance. Other formats ignore it, as mlr does.</summary>
    public FixedWidthColumns? FixedWidthColumns { get; init; }

    /// <summary>Gets the <c>gen</c> pseudo-format's field name and values.</summary>
    public GenReaderOptions Gen { get; init; } = new();

    /// <summary>Gets a value indicating whether recutils input collects a record's repeated keys into an array (<c>--recutils-arrays</c>).</summary>
    public bool RecutilsArrays { get; init; }

    /// <summary>Gets where the JSON reader marks a top-level array; give the writer's <see cref="OutputFormatSettings.JsonList"/> the same instance.</summary>
    public JsonListInput JsonList { get; init; } = new();

    /// <summary>Gets how many records are a batch (<c>--records-per-batch</c>); a YAML reader that meets an error loses the batch in hand.</summary>
    public long RecordsPerBatch { get; init; } = 500;
}
