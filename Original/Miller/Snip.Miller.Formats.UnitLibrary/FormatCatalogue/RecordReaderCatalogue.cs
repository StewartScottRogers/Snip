using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Box;
using Snip.Miller.Formats.Csv;
using Snip.Miller.Formats.Dcf;
using Snip.Miller.Formats.Dkvp;
using Snip.Miller.Formats.Dkvpx;
using Snip.Miller.Formats.FixedWidth;
using Snip.Miller.Formats.Gen;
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
/// Makes the record reader for an input format name, as Go Miller's <c>input.Create</c> does: the names are those the
/// main flags leave in the input format (<c>--icsv</c> leaves <c>csv</c>, <c>--ijsonl</c> leaves <c>json</c>,
/// <c>-i md</c> leaves <c>markdown</c>), matched exactly.
/// </summary>
/// <remarks>Each table holds at most four lambdas: every non-capturing lambda adds a cached-delegate branch to the method that makes it.</remarks>
public static class RecordReaderCatalogue
{
    /// <summary>The formats whose own folder says how to make the reader, or that it is not ported.</summary>
    private static readonly RecordReaderRegistration[] Registrations =
    [
        DcfReaderRegistration.Registration,
        DkvpxReaderRegistration.Registration,
        GenReaderRegistration.Registration,
        RecutilsReaderRegistration.Registration,
        YamlReaderRegistration.Registration,
    ];

    private static readonly HashSet<string> UnportedNames =
        Registrations.Where(format => format.MakeReader is null).Select(format => format.FormatName).ToHashSet(StringComparer.Ordinal);

    private static readonly Dictionary<string, Func<InputFormatSettings, IRecordReader>> Readers =
        new[] { DelimitedReaders(), KeyedReaders(), TableReaders(), RegisteredReaders() }.SelectMany(table => table).ToDictionary(StringComparer.Ordinal);

    /// <summary>Gets the input format names that have a reader.</summary>
    public static IReadOnlyCollection<string> PortedFormatNames => Readers.Keys;

    /// <summary>Gets the input format names mlr 6.24.0 accepts whose reader is not ported yet.</summary>
    public static IReadOnlyCollection<string> NotYetPortedFormatNames => UnportedNames;

    /// <summary>Makes the reader for <paramref name="formatName"/>.</summary>
    /// <param name="formatName">The input format name, such as <c>csv</c>, <c>json</c> or <c>pprint</c>.</param>
    /// <param name="settings">The input options.</param>
    /// <returns>The reader.</returns>
    /// <exception cref="MillerFormatException">mlr 6.24.0 does not know the name (<c>mlr: unrecognized input format "x"</c>), or the reader refuses the options.</exception>
    /// <exception cref="FormatNotYetPortedException">mlr 6.24.0 knows the name, but its reader is not ported yet.</exception>
    public static IRecordReader Create(string formatName, InputFormatSettings settings)
    {
        ArgumentNullException.ThrowIfNull(formatName);
        ArgumentNullException.ThrowIfNull(settings);
        if (Readers.TryGetValue(formatName, out Func<InputFormatSettings, IRecordReader>? makeReader))
        {
            return makeReader(settings);
        }

        throw UnportedNames.Contains(formatName)
            ? new FormatNotYetPortedException(formatName)
            : new MillerFormatException($"mlr: unrecognized input format \"{formatName}\"");
    }

    private static Dictionary<string, Func<InputFormatSettings, IRecordReader>> RegisteredReaders() =>
        Registrations.Select(format => KeyValuePair.Create(format.FormatName, format.MakeReader)).Where(pair => pair.Value is not null).ToDictionary(StringComparer.Ordinal)!;

    private static Dictionary<string, Func<InputFormatSettings, IRecordReader>> DelimitedReaders() => new(StringComparer.Ordinal)
    {
        ["csv"] = s => new CsvRecordReader(s.Reader, s.Csv),
        ["csvlite"] = s => new CsvLiteRecordReader(s.Reader, s.Csv),
        ["tsv"] = s => new TsvRecordReader(s.Reader, s.Tsv),
    };

    private static Dictionary<string, Func<InputFormatSettings, IRecordReader>> KeyedReaders() => new(StringComparer.Ordinal)
    {
        ["dkvp"] = s => new DkvpRecordReader(s.Reader),
        ["nidx"] = s => new NidxRecordReader(s.Reader),
        ["xtab"] = s => new XtabRecordReader(s.Reader),
        ["json"] = s => new JsonRecordReader(s.Reader, s.JsonList),
    };

    private static Dictionary<string, Func<InputFormatSettings, IRecordReader>> TableReaders() => new(StringComparer.Ordinal)
    {
        ["pprint"] = PprintReader,
        ["markdown"] = s => new MarkdownRecordReader(s.Reader, s.Table),
        ["md"] = s => new MarkdownRecordReader(s.Reader, s.Table),
        ["box"] = s => new BoxRecordReader(s.Reader, s.Table),
    };

    private static IRecordReader PprintReader(InputFormatSettings settings) => settings.FixedWidthColumns is null
        ? new PprintRecordReader(settings.Reader, settings.Table, settings.BarredPprintInput)
        : new FixedWidthRecordReader(settings.Reader, settings.Table, settings.FixedWidthColumns, settings.BarredPprintInput);
}
