using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Json;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Xtab;

/// <summary>
/// Writes XTAB: each field on its own line, ended by the field separator (<c>--ofs</c>), its name padded to the widest
/// name's display width, then its value; a field separator alone parts records, and the record separator is not used.
/// A pair separator (<c>--ops</c>) of one character is repeated as the padding; a longer one is written once, unpadded.
/// </summary>
public sealed class XtabRecordWriter : IRecordWriter
{
    private readonly WriterSeparators separators;
    private readonly FieldTextStyle fieldText;
    private readonly bool padWithPairSeparator;
    private readonly bool rightAlignValues;
    private bool wroteRecord;

    /// <summary>Initializes a new instance of the <see cref="XtabRecordWriter"/> class.</summary>
    /// <param name="options">The writer options.</param>
    /// <param name="xtabOptions">The XTAB writer's own options.</param>
    public XtabRecordWriter(RecordWriterOptions options, XtabWriterOptions xtabOptions)
    {
        ArgumentNullException.ThrowIfNull(xtabOptions);
        this.separators = WriterSeparators.Resolve(options, XtabFormat.Separators);
        this.padWithPairSeparator = this.separators.Pair.EnumerateRunes().Count() == 1;
        this.rightAlignValues = xtabOptions.RightAlignValues;
        this.fieldText = options.FieldText;
    }

    /// <inheritdoc/>
    public void WriteRecord(MillerMap record, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(output);
        int nameWidth = 1;
        int valueWidth = 0;
        foreach (KeyValuePair<string, MillerValue> field in record)
        {
            nameWidth = Math.Max(nameWidth, DisplayWidth.Of(field.Key));
            valueWidth = Math.Max(valueWidth, this.rightAlignValues ? DisplayWidth.Of(FieldValueText.Of(field.Value)) : 0);
        }

        if (this.wroteRecord)
        {
            output.Write(this.separators.Field);
        }

        this.wroteRecord = true;
        foreach (KeyValuePair<string, MillerValue> field in record)
        {
            this.WriteField(field.Key, FieldValueText.Of(field.Value), nameWidth, valueWidth, output);
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(TextWriter output)
    {
    }

    private void WriteField(string name, string value, int nameWidth, int valueWidth, TextWriter output)
    {
        output.Write(this.fieldText.Name(name));
        int pairSeparators = this.padWithPairSeparator ? nameWidth - DisplayWidth.Of(name) + 1 : 1;
        for (int count = 0; count < pairSeparators; count++)
        {
            output.Write(this.separators.Pair);
        }

        int valuePad = this.rightAlignValues ? valueWidth - DisplayWidth.Of(value) : 0;
        output.Write(new string(' ', valuePad));
        output.Write(this.fieldText.Value(value));
        output.Write(this.separators.Field);
    }
}
