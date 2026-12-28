using System.Text;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Dkvpx;

/// <summary>
/// Builds one record from its lines, as Miller's <c>pkg/dkvpx</c> reader does: a double quote anywhere opens or closes a
/// quoted stretch, in which <c>""</c> is one quote and separators and line feeds are text. An empty line inside quotes adds
/// no line feed. A repeated name overwrites the earlier value in its place, and a pair without a name takes its position
/// from 1 as its name.
/// </summary>
/// <param name="separators">The separators and how a value is typed.</param>
/// <param name="longestText">The most characters a name or a value may hold.</param>
internal sealed class DkvpxRecordBuilder(DkvpxReaderSeparators separators, int longestText)
{
    private readonly MillerMap record = new();
    private readonly StringBuilder name = new();
    private readonly StringBuilder value = new();
    private bool inQuotes;
    private bool haveName;
    private int pairIndex;

    private StringBuilder Current => this.haveName ? this.value : this.name;

    /// <summary>Takes the record's next line.</summary>
    /// <param name="line">The line, with its line feed if it has one.</param>
    /// <returns>Whether a line feed outside quotes ended the record.</returns>
    /// <exception cref="MillerFormatException">A name or value is too long.</exception>
    public bool TakeLine(string line)
    {
        int at = 0;
        while (at < line.Length)
        {
            if (this.inQuotes)
            {
                at = this.TakeQuoted(line, at);
            }
            else if (line[at] == '\n')
            {
                return true;
            }
            else
            {
                at = this.TakeUnquoted(line, at);
            }
        }

        return false;
    }

    /// <summary>Ends the record, adding the pair in hand unless nothing of it was read.</summary>
    /// <returns>The record.</returns>
    public MillerMap Finish()
    {
        if (this.haveName || this.name.Length > 0)
        {
            this.EndPair();
        }

        return this.record;
    }

    private static bool IsAt(string line, int at, string separator) => string.CompareOrdinal(line, at, separator, 0, separator.Length) == 0;

    private int TakeQuoted(string line, int at)
    {
        int quote = line.IndexOf('"', at);
        if (quote < 0)
        {
            this.TakeRestOfLine(line, at);
            return line.Length;
        }

        this.Append(line, at, quote - at);
        int next = quote + 1;
        if (next < line.Length && line[next] == '"')
        {
            this.Append(line, next, 1);
            return next + 1;
        }

        this.inQuotes = false;
        return next;
    }

    private void TakeRestOfLine(string line, int at)
    {
        bool endsLine = line[^1] == '\n';
        int length = line.Length - at - (endsLine ? 1 : 0);
        this.Append(line, at, length + (endsLine && length > 0 ? 1 : 0));
    }

    private int TakeUnquoted(string line, int at)
    {
        if (line[at] == '"')
        {
            this.inQuotes = true;
            return at + 1;
        }

        if (IsAt(line, at, separators.Field))
        {
            this.EndPair();
            this.pairIndex++;
            return at + separators.Field.Length;
        }

        if (!this.haveName && IsAt(line, at, separators.Pair))
        {
            this.haveName = true;
            return at + separators.Pair.Length;
        }

        int length = char.IsSurrogatePair(line, at) ? 2 : 1;
        this.Append(line, at, length);
        return at + length;
    }

    private void Append(string line, int at, int length) =>
        RecordTextLimit.CheckRoom(this.Current, length, longestText).Append(line, at, length);

    private void EndPair()
    {
        bool named = this.haveName && this.name.Length > 0;
        string fieldName = named ? this.name.ToString() : ReaderSettings.PositionalName(this.pairIndex);
        string text = (this.haveName ? this.value : this.name).ToString();
        this.record.Put(fieldName, separators.InferType(text));
        this.name.Clear();
        this.value.Clear();
        this.haveName = false;
    }
}
