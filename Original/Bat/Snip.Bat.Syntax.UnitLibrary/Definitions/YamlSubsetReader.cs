namespace Snip.Bat.Syntax.Definitions;

/// <summary>Reads the YAML subset .sublime-syntax files use: block mappings and sequences indented with
/// spaces, plain, quoted and block scalars, single-line flow collections, comments, a <c>%YAML</c>
/// directive and a <c>---</c> document start.</summary>
public sealed class YamlSubsetReader
{
    private readonly string[] lines;
    private int index;

    private YamlSubsetReader(string text) => lines = text.ReplaceLineEndings("\n").Split('\n');

    private int LineNumber => Math.Min(index, lines.Length - 1) + 1;

    /// <summary>Reads one YAML document.</summary>
    /// <param name="text">The document's text.</param>
    /// <returns>The document's root node.</returns>
    /// <exception cref="SyntaxDefinitionException">The text is not in the subset; the message names the line.</exception>
    public static YamlNode Read(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new YamlSubsetReader(text).ReadDocument();
    }

    private YamlNode ReadDocument()
    {
        SkipDocumentHeader();
        if (!TryPeekContent(out int indent))
        {
            throw Error("the document is empty");
        }

        YamlNode root = ReadBlock(indent);
        if (TryPeekContent(out _))
        {
            throw Error("this line is outside the document's top-level block");
        }

        return root;
    }

    private void SkipDocumentHeader()
    {
        while (TryPeekContent(out int indent) && lines[index][indent] == '%')
        {
            index++;
        }

        if (TryPeekContent(out int start) && lines[index][start..].TrimEnd() == "---")
        {
            index++;
        }
    }

    private bool TryPeekContent(out int indent)
    {
        for (; index < lines.Length; index++)
        {
            string line = lines[index];
            string trimmed = line.TrimStart(' ');
            if (trimmed.Trim().Length == 0 || trimmed[0] == '#')
            {
                continue;
            }

            if (trimmed[0] == '\t')
            {
                throw Error("a tab indents this line; YAML indents with spaces only");
            }

            indent = line.Length - trimmed.Length;
            return true;
        }

        indent = 0;
        return false;
    }

    private YamlNode ReadBlock(int indent)
    {
        string content = lines[index][indent..];
        if (IsSequenceItem(content))
        {
            return ReadSequence(indent);
        }

        if (YamlInlineReader.TrySplitKey(content, LineNumber, out _, out _))
        {
            return ReadMapping(indent);
        }

        int line = LineNumber;
        index++;
        return ReadValue(content, indent, line);
    }

    private YamlMapping ReadMapping(int indent)
    {
        int line = LineNumber;
        List<KeyValuePair<string, YamlNode>> entries = [];
        HashSet<string> keys = [];
        while (TryPeekContent(out int current) && current >= indent)
        {
            if (current > indent)
            {
                throw Error("this line is indented more than the mapping keys before it");
            }

            KeyValuePair<string, YamlNode> entry = ReadMappingEntry(indent);
            if (!keys.Add(entry.Key))
            {
                throw new SyntaxDefinitionException(entry.Value.Line, $"duplicate key '{entry.Key}'");
            }

            entries.Add(entry);
        }

        return new YamlMapping(entries, line);
    }

    private KeyValuePair<string, YamlNode> ReadMappingEntry(int indent)
    {
        int line = LineNumber;
        if (!YamlInlineReader.TrySplitKey(lines[index][indent..], line, out string key, out string rest))
        {
            throw Error("expected a 'key: value' line");
        }

        index++;
        string value = rest.Trim();
        YamlNode node = value.Length == 0 || value[0] == '#'
            ? ReadNestedValue(indent, line, sameIndentSequence: true)
            : ReadValue(value, indent, line);
        return new(key, node);
    }

    private YamlNode ReadValue(string value, int parentIndent, int line)
    {
        if (value[0] is '|' or '>')
        {
            return new YamlScalar(YamlBlockScalarReader.Read(value, lines, ref index, parentIndent, line), line);
        }

        return YamlInlineReader.Read(value, line);
    }

    private YamlNode ReadNestedValue(int parentIndent, int line, bool sameIndentSequence)
    {
        if (!TryPeekContent(out int indent) || indent < parentIndent)
        {
            return new YamlScalar("", line);
        }

        if (indent > parentIndent)
        {
            return ReadBlock(indent);
        }

        return sameIndentSequence && IsSequenceItem(lines[index][indent..])
            ? ReadSequence(indent)
            : new YamlScalar("", line);
    }

    private YamlSequence ReadSequence(int indent)
    {
        int line = LineNumber;
        List<YamlNode> items = [];
        while (TryPeekContent(out int current) && current >= indent)
        {
            if (current > indent)
            {
                throw Error("this line is indented more than the sequence items before it");
            }

            if (!IsSequenceItem(lines[index][indent..]))
            {
                break;
            }

            items.Add(ReadSequenceItem(indent));
        }

        return new YamlSequence(items, line);
    }

    private YamlNode ReadSequenceItem(int indent)
    {
        int line = LineNumber;
        string afterDash = lines[index][(indent + 1)..];
        string item = afterDash.TrimStart(' ');
        if (item.Length == 0 || item[0] == '#')
        {
            index++;
            return ReadNestedValue(indent, line, sameIndentSequence: false);
        }

        if (IsSequenceItem(item) || YamlInlineReader.TrySplitKey(item, line, out _, out _))
        {
            int itemIndent = indent + 1 + afterDash.Length - item.Length;
            lines[index] = new string(' ', itemIndent) + item;
            return ReadBlock(itemIndent);
        }

        index++;
        return ReadValue(item, indent, line);
    }

    private static bool IsSequenceItem(string content) => content == "-" || content.StartsWith("- ", StringComparison.Ordinal);

    private SyntaxDefinitionException Error(string problem) => new(LineNumber, problem);
}
