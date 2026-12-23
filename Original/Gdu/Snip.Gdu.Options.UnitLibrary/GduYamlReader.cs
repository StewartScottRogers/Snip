using System.Text;

namespace Snip.Gdu.Options;

/// <summary>
/// Reads the YAML a gdu config file holds: block mappings and sequences by indentation, plain
/// scalars folded over deeper lines, one-line flow collections (<see cref="GduYamlFlowReader"/>),
/// single- and double-quoted scalars and <c>#</c> comments. Syntax errors read as yaml.v3's
/// <c>yaml: line N: ...</c> (ADR-0123). The open collections are kept in a list, not on the call
/// stack: a stack overflow cannot be caught, and would end the MCP server (ADR-0266).
/// </summary>
internal sealed class GduYamlReader
{
    /// <summary>The most collections yaml.v3 takes inside each other, counted for block and for flow collections apart.</summary>
    public const int MaximumDepth = 10000;

    private readonly List<Line> lines;
    private readonly Stack<OpenCollection> open = new();
    private int next;

    // The open collections that yaml.v3 counts: all but the sequences aligned with their mapping's keys.
    private int depth;

    // The 1-based line the innermost block mapping being read starts on, or 0 outside one: the
    // context yaml.v3 marks a "did not find expected key" with.
    private int mappingLine;

    // The 1-based line of the last key, or of the last value that starts a line or a sequence item:
    // the context yaml.v3 marks a block collection nested too deep with.
    private int contentLine;

    private GduYamlReader(List<Line> lines) => this.lines = lines;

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
            error = exception.Describe(LastLine(text, exception.IsScannerError));
            return null;
        }
    }

    /// <summary>
    /// The 1-based line yaml.v3 says <paramref name="text"/> ends on. Its parser, unlike its scanner,
    /// ends a last line that has no line feed (measured: <c>a: [</c> gives <c>line 1</c> either way).
    /// </summary>
    private static int LastLine(string text, bool forScanner)
    {
        int lines = text.Count(character => character == '\n') + 1;
        return forScanner || text.EndsWith('\n') ? lines : lines + 1;
    }

    /// <summary>
    /// Reads the root node. A plain scalar root goes on over the lines after it (<c>x</c> then
    /// <c>y</c> is <c>x y</c>); lines left after any other root are ignored, as yaml.v3 does after a
    /// flow collection or a mapping indented deeper than they are.
    /// </summary>
    private GduYamlNode? ReadDocument() => lines.Count == 0 ? null : FoldContinuation(ReadRoot(), -1);

    /// <summary>yaml.v3's error for one collection more than <see cref="MaximumDepth"/> inside each other.</summary>
    public static GduYamlSyntaxException DepthError(int contextLine, int problemLine) =>
        GduYamlSyntaxException.Scanner("exceeded max depth of 10000", contextLine, problemLine);

    private static List<Line> SignificantLines(string text)
    {
        List<Line> significant = [];
        string[] all = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        for (int index = 0; index < all.Length; index++)
        {
            string content = WithoutComment(all[index]).TrimEnd();
            string trimmed = content.TrimStart(' ');
            if (trimmed.Length > 0 && trimmed != "---")
            {
                significant.Add(new Line(content.Length - trimmed.Length, trimmed, 0, index + 1));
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

    private bool IsAtIndent(int indent) => next < lines.Count && lines[next].Indent == indent;

    private bool IsSequenceItemAt(int indent) => IsAtIndent(indent) && lines[next].IsSequenceItem;

    private bool IsDeeperThan(int indent) => next < lines.Count && lines[next].Indent > indent;

    /// <summary>
    /// Reads the root node with every node inside it. Each step reads one more node of the innermost
    /// open collection: a whole one goes into the collection around it, and a collection that opens
    /// gives none yet.
    /// </summary>
    private GduYamlNode ReadRoot()
    {
        GduYamlNode? whole = ReadBlock(lines[0].Indent);
        while (whole is null || open.Count > 0)
        {
            OpenCollection innermost = open.Peek();
            if (whole is not null)
            {
                innermost.Add(whole);
            }

            whole = innermost.IsSequence ? ReadSequenceStep(innermost) : ReadMappingStep(innermost);
        }

        return whole;
    }

    /// <summary>Reads the scalar or flow collection on the next line, or opens the block collection there and returns null.</summary>
    private GduYamlNode? ReadBlock(int indent)
    {
        Line line = lines[next];
        if (line.IsSequenceItem)
        {
            return Open(new OpenCollection(true, indent, line.Number, false, mappingLine));
        }

        contentLine = line.Number;
        string text = line.Text;
        if (KeyEnd(text, line.Number) < 0)
        {
            next++;
            return ReadInline(text, line.Number);
        }

        Open(new OpenCollection(false, indent, line.Number, false, mappingLine));
        mappingLine = line.Number;
        return null;
    }

    /// <summary>Opens <paramref name="collection"/>; returns null, as it is not whole yet.</summary>
    private GduYamlNode? Open(OpenCollection collection)
    {
        depth += collection.AlignedWithKeys ? 0 : 1;
        if (depth > MaximumDepth)
        {
            throw DepthError(contentLine, collection.Line);
        }

        open.Push(collection);
        return null;
    }

    /// <summary>Closes the innermost collection and returns it, whole.</summary>
    private GduYamlNode Close()
    {
        OpenCollection closed = open.Pop();
        depth -= closed.AlignedWithKeys ? 0 : 1;
        mappingLine = closed.OuterMappingLine;
        return closed.ToNode();
    }

    /// <summary>
    /// Reads the next item of <paramref name="sequence"/>, or closes it. A sequence aligned with the
    /// keys of the mapping it belongs to ends at the next key; any other ends only where its
    /// indentation does.
    /// </summary>
    private GduYamlNode? ReadSequenceStep(OpenCollection sequence)
    {
        if (IsSequenceItemAt(sequence.Indent))
        {
            return ReadSequenceItem(sequence.Indent);
        }

        if (!sequence.AlignedWithKeys && IsAtIndent(sequence.Indent))
        {
            throw EndOfSequenceError(sequence.Line, lines[next]);
        }

        return Close();
    }

    /// <summary>yaml.v3's error for a line that is not an item where a sequence's items go on: a key, or text that is not one.</summary>
    private static GduYamlSyntaxException EndOfSequenceError(int sequenceLine, Line line) =>
        KeyEnd(line.Text, line.Number) < 0
            ? GduYamlSyntaxException.Scanner("could not find expected ':'", line.Number, line.Number)
            : GduYamlSyntaxException.Parser("did not find expected '-' indicator", sequenceLine, line.Number);

    private GduYamlNode? ReadSequenceItem(int indent)
    {
        Line line = lines[next];
        if (line.IsBareDash)
        {
            next++;
            return ReadNested(indent, line.Number, false);
        }

        lines[next] = line.AfterDash();
        return ReadBlock(lines[next].Indent);
    }

    /// <summary>Reads the next entry of <paramref name="mapping"/>, or closes it.</summary>
    private GduYamlNode? ReadMappingStep(OpenCollection mapping)
    {
        if (IsSequenceItemAt(mapping.Indent))
        {
            throw GduYamlSyntaxException.Parser("did not find expected key", mappingLine, lines[next].Number);
        }

        if (IsAtIndent(mapping.Indent))
        {
            return ReadMappingEntry(mapping);
        }

        if (IsDeeperThan(mapping.Indent))
        {
            throw GduYamlSyntaxException.Scanner("mapping values are not allowed in this context", 0, lines[next].Number);
        }

        return Close();
    }

    private GduYamlNode? ReadMappingEntry(OpenCollection mapping)
    {
        int number = lines[next].Number;
        string text = lines[next].Text;
        int keyEnd = KeyEnd(text, number);
        if (keyEnd < 0)
        {
            throw GduYamlSyntaxException.Scanner("could not find expected ':'", number, number);
        }

        contentLine = number;
        mapping.StartEntry(ReadScalar(text[..keyEnd].TrimEnd(), number).Text, number);
        string value = text[(keyEnd + 1)..].Trim();
        next++;
        return value.Length > 0 ? FoldContinuation(ReadInline(value, number), mapping.Indent) : ReadNested(mapping.Indent, number, true);
    }

    /// <summary>
    /// A plain scalar value goes on over deeper lines that hold no key, joined by spaces
    /// (<c>a: 1</c> then <c>  - b</c> is <c>1 - b</c>); a deeper line with a key is left for
    /// <see cref="ReadMappingStep"/> to refuse, as is a value that is itself <c>key: value</c>.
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

        StringBuilder text = new(scalar.Text);
        while (IsDeeperThan(indent) && PlainKeyEnd(lines[next].Text) < 0)
        {
            text.Append(' ').Append(lines[next].Text);
            next++;
        }

        return scalar with { Text = text.ToString() };
    }

    /// <summary>Reads what is under a bare <c>-</c> or <c>key:</c>: a deeper block, a sequence aligned with the keys, or nothing, which is null in YAML.</summary>
    private GduYamlNode? ReadNested(int indent, int number, bool sequenceMayAlign)
    {
        if (IsDeeperThan(indent))
        {
            return ReadBlock(lines[next].Indent);
        }

        return sequenceMayAlign && IsSequenceItemAt(indent)
            ? Open(new OpenCollection(true, indent, lines[next].Number, true, mappingLine))
            : new GduYamlScalar("", false, number);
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

    /// <summary>One line of the file that holds more than a comment, or what is left of it after the dashes already read.</summary>
    /// <param name="Indent">The column the text starts in, from 0.</param>
    /// <param name="Source">The line without its indentation and comment.</param>
    /// <param name="Start">Where in <paramref name="Source"/> the text starts: moving it on past a dash copies nothing.</param>
    /// <param name="Number">The 1-based line.</param>
    private readonly record struct Line(int Indent, string Source, int Start, int Number)
    {
        public string Text => Source[Start..];

        public bool IsBareDash => Source.Length == Start + 1 && Source[Start] == '-';

        public bool IsSequenceItem => IsBareDash || Source.AsSpan(Start).StartsWith("- ", StringComparison.Ordinal);

        /// <summary>The line from what follows its dash and spaces; a line never ends in a space, so something does.</summary>
        public Line AfterDash()
        {
            int start = Start + 2;
            while (Source[start] == ' ')
            {
                start++;
            }

            return this with { Indent = Indent + start - Start, Start = start };
        }
    }

    /// <summary>A block sequence or mapping whose end has not been read.</summary>
    private sealed class OpenCollection(bool isSequence, int indent, int line, bool alignedWithKeys, int outerMappingLine)
    {
        private readonly List<GduYamlNode> items = [];
        private readonly List<GduYamlEntry> entries = [];
        private string key = "";
        private int keyLine;

        public bool IsSequence => isSequence;

        public int Indent => indent;

        public int Line => line;

        /// <summary>Whether it is a sequence no deeper than the keys of the mapping it belongs to.</summary>
        public bool AlignedWithKeys => alignedWithKeys;

        /// <summary>The line of the mapping around it, or 0 for none.</summary>
        public int OuterMappingLine => outerMappingLine;

        /// <summary>Sets the key that the next node added is the value of.</summary>
        public void StartEntry(string entryKey, int entryLine)
        {
            key = entryKey;
            keyLine = entryLine;
        }

        public void Add(GduYamlNode node)
        {
            if (isSequence)
            {
                items.Add(node);
            }
            else
            {
                entries.Add(new GduYamlEntry(key, keyLine, node));
            }
        }

        public GduYamlNode ToNode() => isSequence ? new GduYamlSequence(items, line) : new GduYamlMapping(entries, line);
    }
}
