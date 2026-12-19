namespace Snip.Gdu.Options;

/// <summary>
/// Reads the YAML a gdu config file holds: block mappings and sequences by indentation, plain
/// scalars folded over deeper lines, one-line flow collections (<see cref="GduYamlFlowReader"/>),
/// single- and double-quoted scalars and <c>#</c> comments. Syntax errors read as yaml.v3's
/// <c>yaml: line N: ...</c> (ADR-0123).
/// </summary>
internal sealed class GduYamlReader
{
    private readonly List<(int Indent, string Text, int Number)> lines;
    private int next;

    // The 1-based line the innermost block mapping being read starts on, or 0 outside one: the
    // context yaml.v3 marks a "did not find expected key" with.
    private int mappingLine;

    private GduYamlReader(List<(int Indent, string Text, int Number)> lines) => this.lines = lines;

    /// <summary>
    /// Reads <paramref name="text"/>; returns its root node (null for an empty document), or null
    /// with the syntax error in <paramref name="error"/>.
    /// </summary>
    public static GduYamlNode? Read(string text, out string? error)
    {
        GduYamlReader reader = new(SignificantLines(text));
        try
        {
            error = null;
            return reader.ReadDocument();
        }
        catch (GduYamlSyntaxException exception)
        {
            error = exception.Describe(text.Count(character => character == '\n') + 1);
            return null;
        }
    }

    /// <summary>
    /// Reads the root node. A plain scalar root goes on over the lines after it (<c>x</c> then
    /// <c>y</c> is <c>x y</c>); lines left after any other root are ignored, as yaml.v3 does after a
    /// flow collection or a mapping indented deeper than they are.
    /// </summary>
    private GduYamlNode? ReadDocument() => lines.Count == 0 ? null : FoldContinuation(ReadBlock(lines[0].Indent), -1);

    private static List<(int Indent, string Text, int Number)> SignificantLines(string text)
    {
        List<(int Indent, string Text, int Number)> significant = [];
        string[] all = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        for (int index = 0; index < all.Length; index++)
        {
            string content = WithoutComment(all[index]).TrimEnd();
            string trimmed = content.TrimStart(' ');
            if (trimmed.Length > 0 && trimmed != "---")
            {
                significant.Add((content.Length - trimmed.Length, trimmed, index + 1));
            }
        }

        return significant;
    }

    private static string WithoutComment(string line)
    {
        char quote = '\0';
        for (int index = 0; index < line.Length; index++)
        {
            if (quote == '\0' && StartsComment(line, index))
            {
                return line[..index];
            }

            quote = QuoteAfter(quote, line[index]);
        }

        return line;
    }

    private static bool StartsComment(string line, int index) =>
        line[index] == '#' && (index == 0 || char.IsWhiteSpace(line[index - 1]));

    /// <summary>The quote a line is inside after <paramref name="character"/>, or <c>'\0'</c> for none.</summary>
    private static char QuoteAfter(char quote, char character)
    {
        if (quote != '\0')
        {
            return character == quote ? '\0' : quote;
        }

        return GduYamlQuoted.IsQuote(character) ? character : '\0';
    }

    private static bool IsSequenceItem(string text) => text == "-" || text.StartsWith("- ", StringComparison.Ordinal);

    private bool IsAtIndent(int indent) => next < lines.Count && lines[next].Indent == indent;

    private bool IsSequenceItemAt(int indent) => IsAtIndent(indent) && IsSequenceItem(lines[next].Text);

    private bool IsDeeperThan(int indent) => next < lines.Count && lines[next].Indent > indent;

    private GduYamlNode ReadBlock(int indent)
    {
        (int _, string text, int number) = lines[next];
        if (IsSequenceItem(text))
        {
            return ReadSequence(indent, false);
        }

        if (KeyEnd(text, number) < 0)
        {
            next++;
            return ReadInline(text, number);
        }

        return ReadMapping(indent);
    }

    /// <summary>
    /// Reads the items at <paramref name="indent"/>. A sequence aligned with the keys of the mapping
    /// it belongs to ends at the next key; any other ends only where its indentation does.
    /// </summary>
    private GduYamlSequence ReadSequence(int indent, bool alignedWithKeys)
    {
        int line = lines[next].Number;
        List<GduYamlNode> items = [];
        while (IsSequenceItemAt(indent))
        {
            items.Add(ReadSequenceItem(indent));
        }

        if (!alignedWithKeys && IsAtIndent(indent))
        {
            throw EndOfSequenceError(line, lines[next]);
        }

        return new GduYamlSequence(items, line);
    }

    /// <summary>yaml.v3's error for a line that is not an item where a sequence's items go on: a key, or text that is not one.</summary>
    private static GduYamlSyntaxException EndOfSequenceError(int sequenceLine, (int Indent, string Text, int Number) line) =>
        KeyEnd(line.Text, line.Number) < 0
            ? GduYamlSyntaxException.Scanner("could not find expected ':'", line.Number, line.Number)
            : GduYamlSyntaxException.Parser("did not find expected '-' indicator", sequenceLine, line.Number);

    private GduYamlNode ReadSequenceItem(int indent)
    {
        (int _, string text, int number) = lines[next];
        if (text == "-")
        {
            next++;
            return ReadNested(indent, number, false);
        }

        string content = text[2..].TrimStart(' ');
        int contentIndent = indent + text.Length - content.Length;
        lines[next] = (contentIndent, content, number);
        return ReadBlock(contentIndent);
    }

    private GduYamlMapping ReadMapping(int indent)
    {
        int outerMappingLine = mappingLine;
        mappingLine = lines[next].Number;
        List<GduYamlEntry> entries = [];
        while (IsAtIndent(indent) && !IsSequenceItem(lines[next].Text))
        {
            entries.Add(ReadMappingEntry(indent));
        }

        if (IsSequenceItemAt(indent))
        {
            throw GduYamlSyntaxException.Parser("did not find expected key", mappingLine, lines[next].Number);
        }

        if (IsDeeperThan(indent))
        {
            throw GduYamlSyntaxException.Scanner("mapping values are not allowed in this context", 0, lines[next].Number);
        }

        GduYamlMapping mapping = new(entries, mappingLine);
        mappingLine = outerMappingLine;
        return mapping;
    }

    private GduYamlEntry ReadMappingEntry(int indent)
    {
        (int _, string text, int number) = lines[next];
        int keyEnd = KeyEnd(text, number);
        if (keyEnd < 0)
        {
            throw GduYamlSyntaxException.Scanner("could not find expected ':'", number, number);
        }

        string key = ReadScalar(text[..keyEnd].TrimEnd(), number).Text;
        string value = text[(keyEnd + 1)..].Trim();
        next++;
        GduYamlNode node = value.Length > 0 ? FoldContinuation(ReadInline(value, number), indent) : ReadNested(indent, number, true);
        return new GduYamlEntry(key, number, node);
    }

    /// <summary>
    /// A plain scalar value goes on over deeper lines that hold no key, joined by spaces
    /// (<c>a: 1</c> then <c>  - b</c> is <c>1 - b</c>); a deeper line with a key is left for
    /// <see cref="ReadMapping"/> to refuse, as is a value that is itself <c>key: value</c>.
    /// </summary>
    private GduYamlNode FoldContinuation(GduYamlNode value, int indent)
    {
        if (value is not GduYamlScalar { Quoted: false } scalar)
        {
            return value;
        }

        if (PlainKeyEnd(scalar.Text) >= 0)
        {
            throw GduYamlSyntaxException.Scanner("mapping values are not allowed in this context", 0, scalar.Line);
        }

        string text = scalar.Text;
        while (IsDeeperThan(indent) && PlainKeyEnd(lines[next].Text) < 0)
        {
            text += " " + lines[next].Text;
            next++;
        }

        return scalar with { Text = text };
    }

    private GduYamlNode ReadNested(int indent, int number, bool sequenceMayAlign)
    {
        if (IsDeeperThan(indent))
        {
            return ReadBlock(lines[next].Indent);
        }

        return sequenceMayAlign && IsSequenceItemAt(indent) ? ReadSequence(indent, true) : new GduYamlScalar("", false, number);
    }

    /// <summary>Where the <c>:</c> ending a line's key is, or -1 when the line holds no key.</summary>
    private static int KeyEnd(string text, int number)
    {
        if (GduYamlQuoted.IsQuote(text[0]))
        {
            return QuotedKeyEnd(text, number);
        }

        return text[0] is '[' or '{' ? -1 : PlainKeyEnd(text);
    }

    private static int QuotedKeyEnd(string text, int number)
    {
        int colon = ClosingQuote(text, number) + 1;
        return colon < text.Length && text[colon] == ':' && IsValueSeparator(text, colon + 1) ? colon : -1;
    }

    private static int PlainKeyEnd(string text)
    {
        for (int index = 0; index < text.Length; index++)
        {
            if (text[index] == ':' && IsValueSeparator(text, index + 1))
            {
                return index;
            }
        }

        return -1;
    }

    private static bool IsValueSeparator(string text, int index) => index >= text.Length || text[index] == ' ';

    private static int ClosingQuote(string text, int number)
    {
        int close = GduYamlQuoted.ClosingQuote(text, 0);
        return close >= 0 ? close : throw GduYamlSyntaxException.Scanner("found unexpected end of stream", number, GduYamlSyntaxException.StreamEnd);
    }

    private GduYamlNode ReadInline(string text, int number)
    {
        if (text[0] is not ('[' or '{'))
        {
            return ReadScalar(text, number);
        }

        GduYamlNode node = GduYamlFlowReader.Read(text, number, 0, out int end);
        return end == text.Length ? node : throw GduYamlSyntaxException.Parser("did not find expected key", mappingLine, number);
    }

    private GduYamlScalar ReadScalar(string text, int number)
    {
        if (!GduYamlQuoted.IsQuote(text[0]))
        {
            return new GduYamlScalar(text, false, number);
        }

        int close = ClosingQuote(text, number);
        if (close != text.Length - 1)
        {
            throw GduYamlSyntaxException.Parser("did not find expected key", mappingLine, number);
        }

        return new GduYamlScalar(GduYamlQuoted.Unquote(text, 0, close), true, number);
    }
}
