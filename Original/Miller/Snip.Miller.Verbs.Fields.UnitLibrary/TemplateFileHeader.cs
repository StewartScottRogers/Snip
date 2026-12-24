using System.Text;
using System.Text.Unicode;

namespace Snip.Miller.Verbs.Fields;

/// <summary>
/// Reads the header line of the CSV file <c>template -t</c> names, as Miller's copy of Go's <c>encoding/csv</c> does
/// (<c>pkg/go-csv/csv_reader.go</c>, BSD-3-Clause, Copyright (c) 2009 The Go Authors): the delimiter is always a comma, a
/// quoted name can span lines, and an empty first line is one empty name. Columns in messages count bytes from 1. It reads
/// 4,096 bytes at a time and stops after the header, as Go does, so the rest of the file may be large, or a pipe still being written.
/// </summary>
internal sealed class TemplateFileHeader
{
    private const string BareQuote = "bare \" in non-quoted-field";
    private const string UnpairedQuote = "extraneous or missing \" in quoted-field";

    private readonly Stream file;
    private readonly byte[] buffer = new byte[4096];
    private readonly List<string> names = [];
    private int bufferStart;
    private int bufferEnd;

    /// <summary>The current line, one character for each byte: the names are decoded at the end.</summary>
    private string line = string.Empty;
    private int position;
    private int lineNumber;
    private int column;

    private TemplateFileHeader(Stream file) => this.file = file;

    /// <summary>Reads the names.</summary>
    /// <param name="file">The file, at its start.</param>
    /// <returns>The names, in order.</returns>
    /// <exception cref="FormatException">
    /// The header cannot be read; the message is Go's. Or a name has a byte that is not UTF-8, which snip would change where mlr keeps it (ADR-0368).
    /// </exception>
    public static IReadOnlyList<string> Read(Stream file) => new TemplateFileHeader(file).ReadNames();

    private List<string> ReadNames()
    {
        if (!this.StartNextLine())
        {
            throw new FormatException("EOF");
        }

        while (this.ReadName())
        {
        }

        return this.names.ConvertAll(Decode);
    }

    private static string Decode(string name)
    {
        byte[] bytes = Encoding.Latin1.GetBytes(name);
        return Utf8.IsValid(bytes)
            ? Encoding.UTF8.GetString(bytes)
            : throw new FormatException("a field name has a byte that is not UTF-8, which snip cannot keep yet");
    }

    /// <summary>Reads one name and the comma after it.</summary>
    /// <returns>Whether there was a comma, so another name follows.</returns>
    private bool ReadName()
    {
        if (this.position == this.line.Length || this.line[this.position] != '"')
        {
            return this.ReadPlainName();
        }

        this.Skip(1);
        return this.ReadQuotedName();
    }

    private bool ReadPlainName()
    {
        int comma = this.line.IndexOf(',', this.position);
        int end = comma >= 0 ? comma : this.line.Length - (this.line.EndsWith('\n') ? 1 : 0);
        int quote = this.line.IndexOf('"', this.position, end - this.position);
        if (quote >= 0)
        {
            this.Skip(quote - this.position);
            throw this.Error(this.column, BareQuote);
        }

        this.names.Add(this.line[this.position..end]);
        this.Skip(end - this.position);
        return this.SkipComma();
    }

    private bool ReadQuotedName()
    {
        StringBuilder name = new();
        while (true)
        {
            this.ReadUpToQuote(name);
            if (this.position < this.line.Length && this.line[this.position] == '"')
            {
                name.Append('"');
                this.Skip(1);
                continue;
            }

            this.names.Add(name.ToString());
            if (this.SkipComma())
            {
                return true;
            }

            return this.position == this.line.Length || this.line[this.position] == '\n'
                ? false
                : throw this.Error(this.column - 1, UnpairedQuote);
        }
    }

    /// <summary>Reads up to and past the next quote, over as many lines as it takes.</summary>
    private void ReadUpToQuote(StringBuilder name)
    {
        int quote = this.line.IndexOf('"', this.position);
        while (quote < 0)
        {
            name.Append(this.line, this.position, this.line.Length - this.position);
            this.Skip(this.line.Length - this.position);
            if (!this.StartNextLine())
            {
                throw this.Error(this.column, UnpairedQuote);
            }

            quote = this.line.IndexOf('"');
        }

        name.Append(this.line, this.position, quote - this.position);
        this.Skip(quote + 1 - this.position);
    }

    private bool SkipComma()
    {
        if (this.position == this.line.Length || this.line[this.position] != ',')
        {
            return false;
        }

        this.Skip(1);
        return true;
    }

    private void Skip(int length)
    {
        this.column += length;
        this.position += length;
    }

    /// <summary>Moves to the next line.</summary>
    /// <returns>Whether there was anything left on it.</returns>
    private bool StartNextLine()
    {
        string next = this.ReadLine(out bool isEndOfFile);
        if (next.Length == 0 && (isEndOfFile || this.lineNumber > 0))
        {
            return false;
        }

        this.line = next;
        this.position = 0;
        this.column = 1;
        this.lineNumber++;
        return true;
    }

    /// <summary>Reads a line as Go does: with its end, always <c>\n</c>, and without a carriage return that ends the file.</summary>
    /// <param name="isEndOfFile">Whether there was nothing left to read.</param>
    private string ReadLine(out bool isEndOfFile)
    {
        using MemoryStream bytes = new();
        bool isComplete = false;
        while (!isComplete && this.FillBuffer())
        {
            ReadOnlySpan<byte> unread = this.buffer.AsSpan(this.bufferStart, this.bufferEnd - this.bufferStart);
            int newline = unread.IndexOf((byte)'\n');
            isComplete = newline >= 0;
            int length = isComplete ? newline + 1 : unread.Length;
            bytes.Write(unread[..length]);
            this.bufferStart += length;
        }

        isEndOfFile = bytes.Length == 0;
        return WithGosLineEnd(Encoding.Latin1.GetString(bytes.GetBuffer(), 0, (int)bytes.Length));
    }

    private static string WithGosLineEnd(string line)
    {
        if (line.EndsWith("\r\n", StringComparison.Ordinal))
        {
            return line[..^2] + "\n";
        }

        return line.EndsWith('\r') ? line[..^1] : line;
    }

    /// <summary>Reads on when everything read so far was used.</summary>
    /// <returns>Whether there is anything to use.</returns>
    private bool FillBuffer()
    {
        if (this.bufferStart == this.bufferEnd)
        {
            this.bufferStart = 0;
            this.bufferEnd = this.file.Read(this.buffer, 0, this.buffer.Length);
        }

        return this.bufferEnd > 0;
    }

    private FormatException Error(int errorColumn, string reason)
    {
        string record = this.lineNumber == 1 ? string.Empty : "record on line 1; ";
        return new FormatException($"{record}parse error on line {this.lineNumber}, column {errorColumn}: {reason}");
    }
}
