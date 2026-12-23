using System.Text;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Yaml.Output;

/// <summary>
/// Writes one YAML document: a map, or a list of maps, in block style, with <c>{}</c> and <c>[]</c> for the empty ones.
/// Ported from the emitter of mlr's YAML library (<c>emitterc.go</c> of <c>go.yaml.in/yaml/v3</c> 3.0.6, copyright
/// 2006-2011 Kirill Simonov and 2011-2019 Canonical Ltd, MIT licence), without what mlr never asks of it: comments,
/// anchors, folded lines, a line width and flow collections with something in them.
/// </summary>
/// <remarks>The open maps and arrays are on a stack of its own, not the thread's, so no depth of nesting runs out of it.</remarks>
/// <param name="output">Where the text goes.</param>
internal sealed class YamlEmitter(StringBuilder output)
{
    private const int IndentStep = 4;
    private const int ListItemIndent = 2;

    private int column;

    // Whether the last character was white space, and whether the line so far is only indentation and the marks "-", "?" and ":".
    private bool afterWhitespace = true;
    private bool inIndentation = true;

    /// <summary>Writes a record as an item of the list that is the document.</summary>
    /// <param name="record">The record.</param>
    public void WriteListItem(MillerMap record) => this.WriteMap(record, this.WriteItemMark(0));

    /// <summary>Writes a record as the whole document.</summary>
    /// <param name="record">The record.</param>
    public void WriteDocument(MillerMap record) => this.WriteMap(record, 0);

    /// <summary>Writes a list with no items as the whole document.</summary>
    public void WriteEmptyList() => this.WriteToken("[]");

    /// <summary>Ends the document, on a line of its own.</summary>
    public void EndDocument() => this.StartLine(0);

    private static int IndentUnder(int indent) => IndentStep * ((indent + IndentStep) / IndentStep);

    // The indentation when the first line cannot show it, then what becomes of the line breaks at the end: "-" none, "+" all, "" one.
    // As the library does, it gives 4 even where the lines are indented by two under a list item, which mlr itself then misreads.
    private static string LiteralHints(string text)
    {
        string indentation = text[0] == ' ' || YamlCharacters.IsBreak(text[0]) ? "4" : string.Empty;
        if (!YamlCharacters.IsBreak(text[^1]))
        {
            return indentation + "-";
        }

        return text.Length == 1 || YamlCharacters.IsBreak(text[^2]) ? indentation + "+" : indentation;
    }

    private void WriteMap(MillerMap map, int indent)
    {
        Stack<YamlOpenCollection> open = new();
        this.WriteValue(MillerValue.FromMap(map), indent, open);
        while (open.TryPeek(out YamlOpenCollection? collection))
        {
            if (!collection.Children.MoveNext())
            {
                open.Pop();
                continue;
            }

            (string? key, MillerValue value) = collection.Children.Current;
            int valueIndent = key is null ? this.WriteItemMark(collection.Indent) : this.WriteKey(key, collection.Indent);
            this.WriteValue(value, valueIndent, open);
        }
    }

    private void WriteValue(MillerValue value, int indent, Stack<YamlOpenCollection> open)
    {
        YamlOpenCollection? collection = YamlOpenCollection.Of(value, indent);
        if (collection is null)
        {
            this.WriteScalar(YamlScalar.OfValue(value), indent);
        }
        else if (collection.IsEmpty)
        {
            this.WriteToken(value.Kind == MillerValueKind.Map ? "{}" : "[]");
        }
        else
        {
            open.Push(collection);
        }
    }

    private int WriteItemMark(int indent)
    {
        this.StartLine(indent);
        this.WriteMark("-");
        return indent + ListItemIndent;
    }

    private int WriteKey(string key, int indent)
    {
        YamlScalar scalar = YamlScalar.OfText(key);
        int valueIndent = IndentUnder(indent);
        this.StartLine(indent);
        if (scalar.IsSimpleKey)
        {
            this.WriteScalar(scalar, valueIndent);
            this.Append(":");
            return valueIndent;
        }

        this.WriteMark("?");
        this.WriteScalar(scalar, valueIndent);
        this.StartLine(indent);
        this.WriteMark(":");
        return valueIndent;
    }

    private void WriteScalar(YamlScalar scalar, int indent)
    {
        if (scalar.IsBinary)
        {
            this.WriteToken(YamlScalar.BinaryTag);
        }

        switch (scalar.Style)
        {
            case YamlScalarStyle.Literal:
                this.WriteToken("|" + LiteralHints(scalar.Text));
                this.Break('\n');
                this.afterWhitespace = true;
                this.WriteLines(scalar.Text, indent, atLineStart: true);
                break;
            case YamlScalarStyle.SingleQuoted:
                this.WriteToken("'");
                this.WriteLines(scalar.Text.Replace("'", "''", StringComparison.Ordinal), indent, atLineStart: false);
                this.Append("'");
                break;
            case YamlScalarStyle.DoubleQuoted:
                this.WriteToken(YamlDoubleQuotedText.Quote(scalar.Text));
                break;
            default:
                this.WriteToken(scalar.Text);
                break;
        }
    }

    private void WriteLines(string text, int indent, bool atLineStart)
    {
        foreach (char character in text)
        {
            if (YamlCharacters.IsBreak(character))
            {
                this.Break(character);
                atLineStart = true;
                continue;
            }

            if (atLineStart)
            {
                this.StartLine(indent);
                atLineStart = false;
            }

            output.Append(character);
            this.column++;
            this.inIndentation = false;
        }
    }

    private void StartLine(int indent)
    {
        if (!this.inIndentation || this.column > indent || (this.column == indent && !this.afterWhitespace))
        {
            this.Break('\n');
        }

        output.Append(' ', indent - this.column);
        this.column = indent;
        this.afterWhitespace = true;
    }

    private void Break(char lineBreak)
    {
        output.Append(lineBreak);
        this.column = 0;
        this.inIndentation = true;
    }

    // After "-", "?" or ":" the line is still in its indentation, so the first key or item of what follows stands on the same line.
    private void WriteMark(string mark)
    {
        bool wasInIndentation = this.inIndentation;
        this.WriteToken(mark);
        this.inIndentation = wasInIndentation;
    }

    private void WriteToken(string text)
    {
        if (!this.afterWhitespace)
        {
            this.Append(" ");
        }

        this.Append(text);
    }

    private void Append(string text)
    {
        output.Append(text);
        this.column += text.Length;
        this.afterWhitespace = false;
        this.inIndentation = false;
    }
}
