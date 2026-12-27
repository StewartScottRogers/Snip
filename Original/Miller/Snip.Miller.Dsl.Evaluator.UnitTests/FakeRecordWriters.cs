using Snip.Miller.Dsl.Functions;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.FormatCatalogue;

namespace Snip.Miller.Dsl.Evaluator;

/// <summary>
/// The main flags a test's <c>put</c> may take for redirected output, applied over main options that
/// write <see cref="MainFormat"/>, with Snip.Miller.Formats' writers: <c>--o&lt;format&gt;</c>,
/// <c>-o &lt;format&gt;</c>, <c>--ofs &lt;separator&gt;</c>, and <c>--icsv</c> and <c>--jvstack</c>, which
/// change nothing here. A missing value fails with mlr's main-flag message.
/// </summary>
internal sealed class FakeRecordWriters(MillerFunctionRegistry functions, MillerFunctionContext context) : IDslRecordWriters
{
    private static readonly Dictionary<string, string> FormatFlags = new(StringComparer.Ordinal)
    {
        ["--ojson"] = "json",
        ["--ojsonl"] = "jsonl",
        ["--ocsv"] = "csv",
        ["--oxtab"] = "xtab",
        ["--odkvp"] = "dkvp",
    };

    private static readonly HashSet<string> FlagsWithValue = new(StringComparer.Ordinal) { "-o", "--ofs" };

    private static readonly HashSet<string> FlagsWithNoEffect = new(StringComparer.Ordinal) { "--icsv", "--jvstack" };

    public string MainFormat { get; set; } = "dkvp";

    /// <summary>Gets or sets what <see cref="Create"/> throws, as the host does for a format snip has not ported yet.</summary>
    public MillerDslException? Refusal { get; set; }

    public int ParseWriterFlag(IReadOnlyList<string> arguments, int index)
    {
        string flag = arguments[index];
        if (FormatFlags.ContainsKey(flag) || FlagsWithNoEffect.Contains(flag))
        {
            return index + 1;
        }

        if (!FlagsWithValue.Contains(flag))
        {
            return -1;
        }

        return index + 1 < arguments.Count
            ? index + 2
            : throw new MillerDslException($"mlr: option \"{flag}\" missing argument(s).\nPlease run \"mlr --help\" for detailed usage information.\n");
    }

    public IDslRecordWriter Create(IReadOnlyList<string> writerFlags)
    {
        if (this.Refusal is not null)
        {
            throw this.Refusal;
        }

        string format = this.MainFormat;
        string? fieldSeparator = null;
        for (int index = 0; index < writerFlags.Count; index++)
        {
            string flag = writerFlags[index];
            format = flag == "-o" ? writerFlags[++index] : FormatFlags.GetValueOrDefault(flag, format);
            fieldSeparator = flag == "--ofs" ? writerFlags[++index] : fieldSeparator;
        }

        try
        {
            IRecordWriter writer = RecordWriterCatalogue.Create(format, new OutputFormatSettings { Writer = new RecordWriterOptions { FieldSeparator = fieldSeparator } });
            return format is "json" or "jsonl" ? new Writer(writer, null, null) : new Writer(writer, ".", this.JsonText);
        }
        catch (MillerFormatException exception)
        {
            throw new FormatException(exception.Message, exception);
        }
    }

    // mlr writes a map or array in a non-JSON format as its multi-line JSON. The writers of Snip.Miller.Formats do so themselves
    // since BL-397, so rendering it here first is no longer needed.
    private MillerValue JsonText(MillerValue value) =>
        value.Kind is MillerValueKind.Map or MillerValueKind.Array
            ? MillerValue.FromString(functions.Resolve("json_stringify", 2).Implementation!(new MillerFunctionCall("json_stringify", [value, MillerValue.True], context)).OutputText)
            : value;

    private sealed class Writer(IRecordWriter writer, string? flattenSeparator, Func<MillerValue, MillerValue>? collectionText) : IDslRecordWriter
    {
        public string? FlattenSeparator => flattenSeparator;

        public void WriteRecord(MillerMap record, TextWriter output)
        {
            MillerMap written = record;
            if (collectionText is not null)
            {
                written = new MillerMap();
                foreach (KeyValuePair<string, MillerValue> field in record)
                {
                    written.Put(field.Key, collectionText(field.Value));
                }
            }

            writer.WriteRecord(written, output);
        }

        public void EndOfStream(TextWriter output) => writer.EndOfStream(output);
    }
}
