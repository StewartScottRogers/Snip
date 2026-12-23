using System.Text;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Json;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Pprint;

/// <summary>Writes PPRINT: each run of records with the same field names is one block, a header line then a line per record, every column padded to its widest cell; empty values show as <c>-</c>, and blocks are parted by an empty line. Barred output draws a border around each block instead.</summary>
public sealed class PprintRecordWriter : IRecordWriter
{
    private readonly WriterSeparators separators;
    private readonly FieldTextStyle fieldText;
    private readonly PprintWriterOptions options;
    private readonly PprintBorder? border;
    private List<MillerMap> batch = [];
    private string? batchNames;

    /// <summary>Initializes a new instance of the <see cref="PprintRecordWriter"/> class.</summary>
    /// <param name="options">The writer options.</param>
    /// <param name="pprintOptions">The PPRINT options.</param>
    public PprintRecordWriter(RecordWriterOptions options, PprintWriterOptions pprintOptions)
    {
        ArgumentNullException.ThrowIfNull(pprintOptions);
        this.separators = WriterSeparators.Resolve(options, PprintFormat.Separators);
        this.fieldText = options.FieldText;
        this.options = pprintOptions;
        this.border = pprintOptions.Barred || pprintOptions.BarredUnicode ? PprintBorder.Create(this.separators.Field, pprintOptions.BarredUnicode) : null;
    }

    /// <inheritdoc/>
    public void WriteRecord(MillerMap record, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(output);
        string names = string.Join(',', record.Names);
        if (this.batchNames is not null && this.batchNames != names)
        {
            if (this.WriteBatch(output))
            {
                output.Write(this.separators.Record);
            }

            this.batch = [];
        }

        this.batch.Add(record);
        this.batchNames = names;
    }

    /// <inheritdoc/>
    public void EndOfStream(TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(output);
        if (this.batch.Count > 0)
        {
            this.WriteBatch(output);
            this.batch = [];
            this.batchNames = null;
        }
    }

    /// <summary>Writes the held block; a block of records with no fields writes nothing.</summary>
    /// <returns>Whether anything was written.</returns>
    private bool WriteBatch(TextWriter output)
    {
        if (this.batch[0].Count == 0)
        {
            return false;
        }

        Dictionary<string, int> widths = this.ColumnWidths();
        HashSet<string> rightHeaders = this.RightAlignedHeaders();
        if (this.border is null)
        {
            this.WritePlain(output, widths, rightHeaders);
        }
        else
        {
            this.WriteBarred(output, this.border, widths, rightHeaders);
        }

        return true;
    }

    /// <summary>Measures each column: its widest value, an empty one counting as one column for its <c>-</c>, or its name if wider.</summary>
    private Dictionary<string, int> ColumnWidths()
    {
        Dictionary<string, int> widths = [];
        foreach (MillerMap record in this.batch)
        {
            foreach (KeyValuePair<string, MillerValue> field in record)
            {
                int width = Math.Max(TerminalWidth.Of(this.CellText(field.Value)), 1);
                widths[field.Key] = Math.Max(width, widths.GetValueOrDefault(field.Key));
            }
        }

        foreach (string name in widths.Keys)
        {
            widths[name] = Math.Max(widths[name], TerminalWidth.Of(name));
        }

        return widths;
    }

    /// <summary>Under <c>--right-align-numeric</c>, finds the columns whose values are all numeric.</summary>
    private HashSet<string> RightAlignedHeaders()
    {
        HashSet<string> numeric = [];
        HashSet<string> other = [];
        foreach (MillerMap record in this.options.RightAlignNumeric ? this.batch : [])
        {
            foreach (KeyValuePair<string, MillerValue> field in record)
            {
                (field.Value.IsNumeric ? numeric : other).Add(field.Key);
            }
        }

        numeric.ExceptWith(other);
        return numeric;
    }

    private bool HeaderIsRight(string name, HashSet<string> rightHeaders) => this.options.RightAlignAll || rightHeaders.Contains(name);

    private bool ValueIsRight(MillerValue value) => this.options.RightAlignAll || (this.options.RightAlignNumeric && value.IsNumeric);

    private void WritePlain(TextWriter output, Dictionary<string, int> widths, HashSet<string> rightHeaders)
    {
        for (int index = 0; index < this.batch.Count; index++)
        {
            MillerMap record = this.batch[index];
            if (index == 0 && !this.options.HeaderlessOutput)
            {
                this.WritePlainRow(output, record.Names.Select(name => (name, this.fieldText.Name(name), widths[name], this.HeaderIsRight(name, rightHeaders))));
            }

            this.WritePlainRow(output, record.Select(field => this.ValueCell(DashIfEmpty(FieldValueText.Of(field.Value)), field, widths)));
        }
    }

    /// <summary>Gives a value as its cell shows it: in the box format, a bar in it is escaped.</summary>
    private string CellText(MillerValue value) => this.options.Boxed ? FieldValueText.Of(value).Replace("│", "\\│", StringComparison.Ordinal) : FieldValueText.Of(value);

    /// <summary>Gives a value's cell: the text its padding is measured by, the text written, the column's width and its side. mlr measures before control characters become text.</summary>
    private (string Text, string Written, int Width, bool Right) ValueCell(string text, KeyValuePair<string, MillerValue> field, Dictionary<string, int> widths) =>
        (text, this.fieldText.Value(text), widths[field.Key], this.ValueIsRight(field.Value));

    private static string DashIfEmpty(string text) => text.Length == 0 ? "-" : text;

    /// <summary>Writes one line of cells parted by the field separator; a left-aligned last cell is not padded.</summary>
    private void WritePlainRow(TextWriter output, IEnumerable<(string Text, string Written, int Width, bool Right)> cells)
    {
        string separator = string.Empty;
        string? pendingPadding = null;
        foreach ((string text, string written, int width, bool right) in cells)
        {
            output.Write(pendingPadding);
            output.Write(separator);
            string padding = new(' ', Math.Max(width - TerminalWidth.Of(text), 0));
            output.Write(right ? padding : string.Empty);
            output.Write(written);
            pendingPadding = right ? string.Empty : padding;
            separator = this.separators.Field;
        }

        output.Write(this.separators.Record);
    }

    private void WriteBarred(TextWriter output, PprintBorder chars, Dictionary<string, int> widths, HashSet<string> rightHeaders)
    {
        this.WriteBarredHeader(output, chars, this.batch[0].Names, widths, rightHeaders);
        for (int index = 0; index < this.batch.Count; index++)
        {
            if (index > 0 && this.options.Boxed)
            {
                this.WriteRule(output, chars, chars.Middle, this.batch[index - 1].Names, widths);
            }

            this.WriteBarredRow(output, chars, this.batch[index].Select(field => this.ValueCell(this.CellText(field.Value), field, widths)));
        }

        this.WriteRule(output, chars, chars.Bottom, this.batch[^1].Names, widths);
    }

    /// <summary>Writes the top rule, the header row and the rule below it; without headers, only the box format's top rule.</summary>
    private void WriteBarredHeader(TextWriter output, PprintBorder chars, IReadOnlyList<string> names, Dictionary<string, int> widths, HashSet<string> rightHeaders)
    {
        if (!this.options.HeaderlessOutput || this.options.Boxed)
        {
            this.WriteRule(output, chars, chars.Top, names, widths);
        }

        if (this.options.HeaderlessOutput)
        {
            return;
        }

        this.WriteBarredRow(output, chars, names.Select(name => (name, this.fieldText.Name(name), widths[name], this.HeaderIsRight(name, rightHeaders))));
        this.WriteRule(output, chars, chars.Middle, names, widths);
    }

    private void WriteRule(TextWriter output, PprintBorder chars, (string Start, string Joint, string End) rule, IReadOnlyList<string> names, Dictionary<string, int> widths)
    {
        StringBuilder line = new(rule.Start);
        string joint = string.Empty;
        foreach (string name in names)
        {
            line.Append(joint);
            line.Insert(line.Length, chars.Line, widths[name]);
            joint = rule.Joint;
        }

        line.Append(rule.End);
        output.Write(line.ToString());
        output.Write(this.separators.Record);
    }

    private void WriteBarredRow(TextWriter output, PprintBorder chars, IEnumerable<(string Text, string Written, int Width, bool Right)> cells)
    {
        output.Write(chars.RowStart);
        string joint = string.Empty;
        foreach ((string text, string written, int width, bool right) in cells)
        {
            output.Write(joint);
            int padding = width - TerminalWidth.Of(text);
            TerminalWidth.WriteSpaces(output, right ? padding : 0);
            output.Write(written);
            TerminalWidth.WriteSpaces(output, right ? 0 : padding);
            joint = chars.RowJoint;
        }

        output.Write(chars.RowEnd);
        output.Write(this.separators.Record);
    }
}
