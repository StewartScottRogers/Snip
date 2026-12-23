using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Box;
using Snip.Miller.Formats.Csv;
using Snip.Miller.Formats.Dcf;
using Snip.Miller.Formats.Dkvp;
using Snip.Miller.Formats.Dkvpx;
using Snip.Miller.Formats.Json;
using Snip.Miller.Formats.Markdown;
using Snip.Miller.Formats.Nidx;
using Snip.Miller.Formats.Pprint;
using Snip.Miller.Formats.Recutils;
using Snip.Miller.Formats.Tsv;
using Snip.Miller.Formats.Xtab;
using Snip.Miller.Formats.Yaml;

namespace Snip.Miller.Formats.FormatCatalogue;

/// <summary>
/// Makes the record writer for an output format name, as Go Miller's <c>output.Create</c> does: the names are those the
/// main flags leave in the output format (<c>--ojson</c> and <c>--ojsonl</c> leave <c>json</c> and <c>jsonl</c>,
/// <c>--c2b</c> leaves <c>pprint</c> with barred output), matched exactly.
/// </summary>
/// <remarks>Each table holds at most four lambdas: every non-capturing lambda adds a cached-delegate branch to the method that makes it.</remarks>
public static class RecordWriterCatalogue
{
    /// <summary>The formats whose own folder says how to make the writer, or that it is not ported.</summary>
    private static readonly RecordWriterRegistration[] Registrations =
    [
        DcfWriterRegistration.Registration,
        DkvpxWriterRegistration.Registration,
        RecutilsWriterRegistration.Registration,
        YamlWriterRegistration.Registration,
    ];

    private static readonly HashSet<string> UnportedNames =
        Registrations.Where(format => format.MakeWriter is null).Select(format => format.FormatName).ToHashSet(StringComparer.Ordinal);

    private static readonly Dictionary<string, Func<OutputFormatSettings, IRecordWriter>> Writers =
        new[] { DelimitedWriters(), KeyedWriters(), JsonWriters(), TableWriters(), RegisteredWriters() }.SelectMany(table => table).ToDictionary(StringComparer.Ordinal);

    /// <summary>Gets the output format names that have a writer.</summary>
    public static IReadOnlyCollection<string> PortedFormatNames => Writers.Keys;

    /// <summary>Gets the output format names mlr 6.24.0 accepts whose writer is not ported yet.</summary>
    public static IReadOnlyCollection<string> NotYetPortedFormatNames => UnportedNames;

    /// <summary>Makes the writer for <paramref name="formatName"/>.</summary>
    /// <param name="formatName">The output format name, such as <c>csv</c>, <c>jsonl</c> or <c>pprint</c>.</param>
    /// <param name="settings">The output options.</param>
    /// <returns>The writer.</returns>
    /// <exception cref="MillerFormatException">mlr 6.24.0 does not know the name (<c>mlr: output file format "x" not found</c>), or the writer refuses the options.</exception>
    /// <exception cref="FormatNotYetPortedException">mlr 6.24.0 knows the name, but its writer is not ported yet.</exception>
    public static IRecordWriter Create(string formatName, OutputFormatSettings settings)
    {
        ArgumentNullException.ThrowIfNull(formatName);
        ArgumentNullException.ThrowIfNull(settings);
        if (Writers.TryGetValue(formatName, out Func<OutputFormatSettings, IRecordWriter>? makeWriter))
        {
            return makeWriter(settings);
        }

        throw UnportedNames.Contains(formatName)
            ? new FormatNotYetPortedException(formatName)
            : new MillerFormatException($"mlr: output file format \"{formatName}\" not found");
    }

    private static Dictionary<string, Func<OutputFormatSettings, IRecordWriter>> RegisteredWriters() =>
        Registrations.Select(format => KeyValuePair.Create(format.FormatName, format.MakeWriter)).Where(pair => pair.Value is not null).ToDictionary(StringComparer.Ordinal)!;

    private static Dictionary<string, Func<OutputFormatSettings, IRecordWriter>> DelimitedWriters() => new(StringComparer.Ordinal)
    {
        ["csv"] = s => new CsvRecordWriter(s.Writer, s.Csv),
        ["csvlite"] = s => new CsvLiteRecordWriter(s.Writer, s.Csv),
        ["tsv"] = s => new TsvRecordWriter(s.Writer, s.Csv.HeaderlessOutput),
    };

    private static Dictionary<string, Func<OutputFormatSettings, IRecordWriter>> KeyedWriters() => new(StringComparer.Ordinal)
    {
        ["dkvp"] = s => new DkvpRecordWriter(s.Writer),
        ["nidx"] = s => new NidxRecordWriter(s.Writer),
        ["xtab"] = s => new XtabRecordWriter(s.Writer, s.Xtab),
    };

    private static Dictionary<string, Func<OutputFormatSettings, IRecordWriter>> JsonWriters() => new(StringComparer.Ordinal)
    {
        ["json"] = s => new JsonRecordWriter(s.Json, s.JsonList, s.Writer.FieldText),
        ["jsonl"] = s => new JsonLinesRecordWriter(s.Json.QuoteAll, s.Writer.FieldText),
    };

    private static Dictionary<string, Func<OutputFormatSettings, IRecordWriter>> TableWriters() => new(StringComparer.Ordinal)
    {
        ["pprint"] = s => new PprintRecordWriter(s.Writer, s.Pprint),
        ["markdown"] = s => new MarkdownRecordWriter(s.Writer, s.Markdown),
        ["md"] = s => new MarkdownRecordWriter(s.Writer, s.Markdown),
        ["box"] = s => new BoxRecordWriter(s.Writer, s.Pprint),
    };
}
