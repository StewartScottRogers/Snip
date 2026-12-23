using System.Text;

namespace Snip.Miller.Verbs.Fields;

/// <summary>
/// Reads the header line of the CSV file <c>template -t</c> names, as Miller's copy of Go's <c>encoding/csv</c> does
/// (<c>pkg/go-csv/csv_reader.go</c>, BSD-3-Clause, Copyright (c) 2009 The Go Authors): the delimiter is always a comma, a
/// quoted name can span lines, and an empty first line is one empty name. Columns in messages count UTF-8 bytes from 1.
/// </summary>
internal sealed class TemplateFileHeader
{
    private const string BareQuote = "bare \" in non-quoted-field";
    private const string UnpairedQuote = "extraneous or missing \" in quoted-field";

    private readonly string text;
    private readonly List<string> names = [];
    private int nextLineStart;
    private string line = string.Empty;
    private int position;
    private int lineNumber;
    private int column;

    // Go reads every line end as \n, and drops a carriage return that ends the file.
    private TemplateFileHeader(string text) =>
        this.text = (text.EndsWith('\r') ? text[..^1] : text).Replace("\r\n", "\n", StringComparison.Ordinal);

    /// <summary>Reads the names.</summary>
    /// <param name="text">The file's text.</param>
    /// <returns>The names, in order.</returns>
    /// <exception cref="FormatException">The header cannot be read; the message is Go's.</exception>
    public static IReadOnlyList<string> Read(string text) =>
        text.Length == 0 ? throw new FormatException("EOF") : new TemplateFileHeader(text).ReadNames();

    private List<string> ReadNames()
    {
        this.StartNextLine();
        while (this.ReadName())
        {
        }

        return this.names;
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
        this.column += Encoding.UTF8.GetByteCount(this.line.AsSpan(this.position, length));
        this.position += length;
    }

    /// <summary>Moves to the next line.</summary>
    /// <returns>Whether there was anything left on it.</returns>
    private bool StartNextLine()
    {
        int newline = this.text.IndexOf('\n', this.nextLineStart);
        int end = newline < 0 ? this.text.Length : newline + 1;
        if (end == this.nextLineStart && this.lineNumber > 0)
        {
            return false;
        }

        this.line = this.text[this.nextLineStart..end];
        this.nextLineStart = end;
        this.position = 0;
        this.column = 1;
        this.lineNumber++;
        return true;
    }

    private FormatException Error(int errorColumn, string reason)
    {
        string record = this.lineNumber == 1 ? string.Empty : "record on line 1; ";
        return new FormatException($"{record}parse error on line {this.lineNumber}, column {errorColumn}: {reason}");
    }
}
