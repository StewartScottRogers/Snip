using Snip.Miller.Dsl.Evaluator;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Flatten;
using Snip.Miller.Formats.FormatCatalogue;
using Snip.Miller.Formats.Json;
using Snip.Miller.Options;
using Snip.Miller.Records;

namespace Snip.Miller;

/// <summary>
/// The record writers <c>tee</c> and <c>emit</c> redirects write with: the main output options with <c>put</c>'s or
/// <c>filter</c>'s own main flags (<c>put --ojson</c>) applied over a copy of them, as mlr 6.24.0 does.
/// </summary>
/// <param name="options">The main options.</param>
/// <param name="readFile">Reads a file a main flag names.</param>
/// <param name="collectionText">Writes map and array fields as JSON text for formats without nesting.</param>
internal sealed class MillerRedirectRecordWriters(MillerOptions options, Func<string, MillerFileRead> readFile, MillerCollectionText collectionText) : IDslRecordWriters
{
    private readonly MillerOptions scratch = new();

    /// <inheritdoc/>
    public int ParseWriterFlag(IReadOnlyList<string> arguments, int index)
    {
        MillerMainFlagParse parse = MillerMainFlags.Parse(arguments, index, this.scratch, readFile);
        if (!parse.IsMainFlag)
        {
            return -1;
        }

        return parse.ErrorMessage is null ? parse.End : throw new MillerDslException(parse.ErrorMessage + "\n");
    }

    /// <inheritdoc/>
    public IDslRecordWriter Create(IReadOnlyList<string> writerFlags)
    {
        MillerOptions writerOptions = MillerOptionsCopy.Of(options);
        for (int index = 0; index < writerFlags.Count;)
        {
            index = MillerMainFlags.Parse(writerFlags, index, writerOptions, readFile).End;
        }

        MillerWriterOptions writer = writerOptions.Writer;
        try
        {
            // Unchanged even for "> stdout" and "> stderr" at a terminal: mlr replaces control characters only in the records that end the chain.
            IRecordWriter recordWriter = RecordWriterCatalogue.Create(writer.OutputFileFormat, MillerFormatSettings.Output(writer, new JsonListInput(), FieldTextStyle.Unchanged));
            bool flattens = AutoFlattenRule.Flattens(writer.OutputFileFormat, autoFlatten: true);
            return new Writer(recordWriter, flattens ? writer.FlattenSeparator : null, flattens ? collectionText : null);
        }
        catch (MillerFormatException exception)
        {
            throw new FormatException(exception.Message, exception);
        }
        catch (FormatNotYetPortedException exception)
        {
            StringWriter answer = new();
            int exitCode = MillerHelp.NotYetPorted($"the {exception.Message} format", answer);
            throw new MillerDslException(answer.ToString(), exception) { ExitCode = exitCode };
        }
    }

    /// <summary>One redirect's writer.</summary>
    /// <param name="writer">The format's writer.</param>
    /// <param name="flattenSeparator">The separator emit flattens with, or <see langword="null"/> for JSON.</param>
    /// <param name="collectionText">Writes map and array fields as JSON text, or <see langword="null"/> for JSON.</param>
    private sealed class Writer(IRecordWriter writer, string? flattenSeparator, MillerCollectionText? collectionText) : IDslRecordWriter
    {
        public string? FlattenSeparator => flattenSeparator;

        public void WriteRecord(MillerMap record, TextWriter output) => writer.WriteRecord(collectionText?.Render(record) ?? record, output);

        public void EndOfStream(TextWriter output) => writer.EndOfStream(output);
    }
}
