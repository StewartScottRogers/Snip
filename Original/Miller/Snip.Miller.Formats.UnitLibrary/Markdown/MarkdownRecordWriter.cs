using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Json;
using Snip.Miller.Formats.Pprint;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Markdown;

/// <summary>Writes Markdown tables: a header row and a separator row whenever the field names change, then a row per record, each <c>|</c> in a value escaped as <c>\|</c>; blocks are parted by an empty line.</summary>
public sealed class MarkdownRecordWriter : IRecordWriter
{
    private const int MarkerWidth = 3;
    private const int RightMarkerWidth = 4;

    private readonly string recordSeparator;
    private readonly FieldTextStyle fieldText;
    private readonly MarkdownWriterOptions options;
    private string lastNames = string.Empty;
    private List<MillerMap> batch = [];
    private string? batchNames;
    private bool batchWritten;

    /// <summary>Initializes a new instance of the <see cref="MarkdownRecordWriter"/> class.</summary>
    /// <param name="options">The writer options; only the record separator applies.</param>
    /// <param name="markdownOptions">The Markdown options.</param>
    public MarkdownRecordWriter(RecordWriterOptions options, MarkdownWriterOptions markdownOptions)
    {
        ArgumentNullException.ThrowIfNull(markdownOptions);
        this.recordSeparator = WriterSeparators.Resolve(options, MarkdownFormat.Separators).Record;
        this.fieldText = options.FieldText;
        this.options = markdownOptions;
    }

    /// <inheritdoc/>
    public void WriteRecord(MillerMap record, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(output);
        if (this.options.Aligned)
        {
            this.HoldAligned(record, output);
        }
        else
        {
            this.WriteStreaming(record, output);
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(output);
        if (this.batch.Count > 0)
        {
            this.WriteBatch(output);
        }
    }

    private static string Escape(MillerValue value) => FieldValueText.Of(value).Replace("|", "\\|", StringComparison.Ordinal);

    private void WriteStreaming(MillerMap record, TextWriter output)
    {
        string names = string.Join(',', record.Names);
        if (this.lastNames.Length > 0 && names != this.lastNames)
        {
            this.lastNames = string.Empty;
            output.Write(this.recordSeparator);
        }

        if (this.lastNames.Length == 0)
        {
            this.WriteLine(output, record.Names.Select(this.fieldText.Name));
            this.WriteLine(output, record.Select(field => this.options.RightAlignNumeric && field.Value.IsNumeric ? "---:" : "---"));
            this.lastNames = names;
        }

        this.WriteLine(output, record.Select(field => this.fieldText.Value(Escape(field.Value))));
    }

    private void WriteLine(TextWriter output, IEnumerable<string> cells)
    {
        output.Write('|');
        foreach (string cell in cells)
        {
            output.Write(' ');
            output.Write(cell);
            output.Write(" |");
        }

        output.Write(this.recordSeparator);
    }

    private void HoldAligned(MillerMap record, TextWriter output)
    {
        string names = string.Join(',', record.Names);
        if (this.batchNames is not null && this.batchNames != names)
        {
            this.WriteBatch(output);
        }

        this.batch.Add(record);
        this.batchNames = names;
    }

    /// <summary>Writes the held block with every column padded to its widest cell, at least as wide as its marker; right-aligned columns are padded on the left.</summary>
    private void WriteBatch(TextWriter output)
    {
        if (this.batchWritten)
        {
            output.Write(this.recordSeparator);
        }

        MillerMap first = this.batch[0];
        HashSet<string> right = this.RightAlignedColumns(first);
        Dictionary<string, int> widths = this.ColumnWidths(first, right);
        this.WriteAlignedLine(output, first.Names.Select(name => (name, this.fieldText.Name(name), widths[name], right.Contains(name))));
        this.WriteAlignedLine(output, first.Names.Select(name => right.Contains(name) ? ("---:", "---:", widths[name], true) : ("---", "---", widths[name], false)));
        foreach (MillerMap record in this.batch)
        {
            this.WriteAlignedLine(output, record.Select(field => (Escape(field.Value), this.fieldText.Value(Escape(field.Value)), widths[field.Key], right.Contains(field.Key))));
        }

        this.batch = [];
        this.batchNames = null;
        this.batchWritten = true;
    }

    /// <summary>Measures each column: its widest escaped value, or its name or marker if wider.</summary>
    private Dictionary<string, int> ColumnWidths(MillerMap first, HashSet<string> right)
    {
        Dictionary<string, int> widths = [];
        foreach (string name in first.Names)
        {
            widths[name] = Math.Max(TerminalWidth.Of(name), right.Contains(name) ? RightMarkerWidth : MarkerWidth);
        }

        foreach (MillerMap record in this.batch)
        {
            foreach (KeyValuePair<string, MillerValue> field in record)
            {
                widths[field.Key] = Math.Max(widths[field.Key], TerminalWidth.Of(Escape(field.Value)));
            }
        }

        return widths;
    }

    /// <summary>Under <c>--right-align-numeric</c>, finds the first record's columns whose values are numeric in every record.</summary>
    private HashSet<string> RightAlignedColumns(MillerMap first)
    {
        HashSet<string> right = this.options.RightAlignNumeric ? [.. first.Names] : [];
        foreach (MillerMap record in this.batch)
        {
            foreach (KeyValuePair<string, MillerValue> field in record)
            {
                if (!field.Value.IsNumeric)
                {
                    right.Remove(field.Key);
                }
            }
        }

        return right;
    }

    /// <summary>Writes one row. A cell is padded by the width of its text before control characters become text, as mlr does, not of what is written.</summary>
    private void WriteAlignedLine(TextWriter output, IEnumerable<(string Text, string Written, int Width, bool Right)> cells)
    {
        output.Write('|');
        foreach ((string text, string written, int width, bool right) in cells)
        {
            int padding = width - TerminalWidth.Of(text);
            output.Write(' ');
            TerminalWidth.WriteSpaces(output, right ? padding : 0);
            output.Write(written);
            TerminalWidth.WriteSpaces(output, right ? 0 : padding);
            output.Write(" |");
        }

        output.Write(this.recordSeparator);
    }
}
