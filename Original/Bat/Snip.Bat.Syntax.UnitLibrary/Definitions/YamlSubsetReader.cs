using System.Text;

namespace Snip.Bat.Syntax.Definitions;

/// <summary>Reads the YAML subset .sublime-syntax files use: block mappings and sequences indented with
/// spaces, plain, quoted and block scalars (plain and quoted ones folded over continuation lines), flow
/// collections over one or more lines, anchors (<c>&amp;name</c>) and aliases (<c>*name</c>), comments, a
/// <c>%YAML</c> directive, a <c>---</c> document start and a <c>...</c> document end.</summary>
public sealed class YamlSubsetReader
{
    private const string BlockScalarIndicators = "|>";
    private const string QuoteIndicators = "'\"";
    private const string FlowIndicators = "[{";

    private readonly string[] lines;
    private readonly Dictionary<string, YamlNode> anchors = new(StringComparer.Ordinal);
    private int index;
    private int depth;

    private YamlSubsetReader(string text)
        => lines = [.. text.ReplaceLineEndings("\n").Split('\n').TakeWhile(line => line.TrimEnd() != "...")];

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

        if (TryPeekContent(out int start) && IsDocumentStart(lines[index][start..].TrimEnd()))
        {
            index++;
        }
    }

    private static bool IsDocumentStart(string content)
        => content == "---" || (content.StartsWith("--- ", StringComparison.Ordinal) && content[4..].TrimStart(' ').StartsWith('#'));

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
        EnterValue();
        YamlNode node = ReadBlockContent(indent);
        depth--;
        return node;
    }

    // Everything that reads a value inside another goes through here, so no document can exhaust the stack.
    private void EnterValue()
    {
        if (++depth > SyntaxDefinitionLimits.DeepestYaml)
        {
            throw Error("the document is nested too deeply");
        }
    }

    private YamlNode ReadBlockContent(int indent)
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
        return ReadEntryValue(content, indent - 1, line, sameIndentSequence: false);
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
        return new(key, ReadEntryValue(rest.Trim(), indent, line, sameIndentSequence: true));
    }

    private YamlNode ReadEntryValue(string value, int parentIndent, int line, bool sameIndentSequence)
    {
        if (value.Length == 0 || value[0] == '#')
        {
            return ReadNestedValue(parentIndent, line, sameIndentSequence);
        }

        return value[0] switch
        {
            '&' => ReadAnchored(value, parentIndent, line, sameIndentSequence),
            '*' => ReadAlias(value, line),
            _ => ReadValue(value, parentIndent, line),
        };
    }

    private YamlNode ReadAnchored(string value, int parentIndent, int line, bool sameIndentSequence)
    {
        string name = TakeIndicatorName(value);
        EnterValue();
        YamlNode node = ReadEntryValue(value[(name.Length + 1)..].Trim(), parentIndent, line, sameIndentSequence);
        depth--;
        anchors[name] = node;
        return node;
    }

    private YamlNode ReadAlias(string value, int line)
    {
        string name = TakeIndicatorName(value);
        string after = value[(name.Length + 1)..].Trim();
        if (after.Length > 0 && after[0] != '#')
        {
            throw new SyntaxDefinitionException(line, "unexpected text after the alias");
        }

        return anchors.TryGetValue(name, out YamlNode? node)
            ? node
            : throw new SyntaxDefinitionException(line, $"the alias '*{name}' names no anchor before it");
    }

    private static string TakeIndicatorName(string value)
    {
        int end = value.IndexOf(' ', StringComparison.Ordinal);
        return value[1..(end < 0 ? value.Length : end)];
    }

    private YamlNode ReadValue(string value, int parentIndent, int line)
    {
        if (BlockScalarIndicators.Contains(value[0], StringComparison.Ordinal))
        {
            return new YamlScalar(YamlBlockScalarReader.Read(value, lines, ref index, parentIndent, line), line);
        }

        if (QuoteIndicators.Contains(value[0], StringComparison.Ordinal))
        {
            return ReadClosedOverLines(value, line, skipsComments: false);
        }

        return FlowIndicators.Contains(value[0], StringComparison.Ordinal)
            ? ReadClosedOverLines(value, line, skipsComments: true)
            : YamlInlineReader.Read(FoldPlainContinuation(value, parentIndent), line);
    }

    private YamlNode ReadClosedOverLines(string value, int line, bool skipsComments)
    {
        string text = value.TrimEnd(' ');
        for (int continuations = 0; ; continuations++)
        {
            try
            {
                return YamlInlineReader.Read(text, line);
            }
            catch (SyntaxDefinitionException) when (continuations < SyntaxDefinitionLimits.MostContinuationLines && TryTakeContinuationLine(skipsComments, out string next))
            {
                text = Fold(text, next);
            }
        }
    }

    private bool TryTakeContinuationLine(bool skipsComments, out string next)
    {
        while (index < lines.Length)
        {
            next = lines[index++].Trim(' ');
            if (!skipsComments || !next.StartsWith('#'))
            {
                return true;
            }
        }

        next = "";
        return false;
    }

    private string FoldPlainContinuation(string value, int parentIndent)
    {
        StringBuilder text = new(value.TrimEnd(' '));
        int blankLines = 0;
        for (int next = index; next < lines.Length; next++)
        {
            string trimmed = lines[next].Trim(' ');
            if (trimmed.Length == 0)
            {
                blankLines++;
                continue;
            }

            if (!IsPlainContinuation(lines[next], trimmed, parentIndent))
            {
                break;
            }

            text.Append(blankLines == 0 ? " " : new string('\n', blankLines)).Append(trimmed);
            blankLines = 0;
            index = next + 1;
        }

        return text.ToString();
    }

    private static bool IsPlainContinuation(string line, string trimmed, int parentIndent)
        => line.Length - line.TrimStart(' ').Length > parentIndent
            && trimmed[0] != '#'
            && !IsSequenceItem(trimmed)
            && !YamlInlineReader.TrySplitKey(trimmed, 0, out _, out _);

    private static string Fold(string text, string next)
        => next.Length == 0 ? text + "\n" : string.Concat(text, text.EndsWith('\n') ? "" : " ", next);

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
        if (item.Length > 0 && item[0] != '#' && (IsSequenceItem(item) || YamlInlineReader.TrySplitKey(item, line, out _, out _)))
        {
            int itemIndent = indent + 1 + afterDash.Length - item.Length;
            lines[index] = new string(' ', itemIndent) + item;
            return ReadBlock(itemIndent);
        }

        index++;
        return ReadEntryValue(item.TrimEnd(' '), indent, line, sameIndentSequence: false);
    }

    private static bool IsSequenceItem(string content) => content == "-" || content.StartsWith("- ", StringComparison.Ordinal);

    private SyntaxDefinitionException Error(string problem) => new(LineNumber, problem);
}
