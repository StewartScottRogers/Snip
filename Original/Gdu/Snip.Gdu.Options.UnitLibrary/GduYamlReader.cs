using System.Globalization;
using System.Text;

namespace Snip.Gdu.Options;

/// <summary>
/// Reads the YAML a gdu config file holds: block mappings and sequences by indentation, one-line
/// flow sequences (<c>[a, b]</c>) and empty flow mappings (<c>{}</c>), plain, single- and
/// double-quoted scalars and <c>#</c> comments. Syntax errors read as yaml.v3's
/// <c>yaml: line N: ...</c> (ADR-0040).
/// </summary>
internal sealed class GduYamlReader
{
    private readonly List<(int Indent, string Text, int Number)> lines;
    private int next;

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
            GduYamlNode? root = reader.lines.Count == 0 ? null : reader.ReadBlock(reader.lines[0].Indent);
            if (reader.next < reader.lines.Count)
            {
                throw Syntax(reader.lines[reader.next].Number, "did not find expected <document start>");
            }

            return root;
        }
        catch (FormatException exception)
        {
            error = exception.Message;
            return null;
        }
    }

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
            char character = line[index];
            if (quote != '\0')
            {
                quote = character == quote ? '\0' : quote;
            }
            else if (character is '"' or '\'')
            {
                quote = character;
            }
            else if (character == '#' && (index == 0 || char.IsWhiteSpace(line[index - 1])))
            {
                return line[..index];
            }
        }

        return line;
    }

    private static FormatException Syntax(int line, string message) =>
        new(string.Create(CultureInfo.InvariantCulture, $"yaml: line {line}: {message}"));

    private static bool IsSequenceItem(string text) => text == "-" || text.StartsWith("- ", StringComparison.Ordinal);

    private GduYamlNode ReadBlock(int indent)
    {
        (int _, string text, int number) = lines[next];
        if (IsSequenceItem(text))
        {
            return ReadSequence(indent);
        }

        if (KeyEnd(text, number) < 0)
        {
            next++;
            return ReadInline(text, number);
        }

        return ReadMapping(indent);
    }

    private GduYamlSequence ReadSequence(int indent)
    {
        int line = lines[next].Number;
        List<GduYamlNode> items = [];
        while (next < lines.Count && lines[next].Indent == indent && IsSequenceItem(lines[next].Text))
        {
            (int _, string text, int number) = lines[next];
            if (text == "-")
            {
                next++;
                items.Add(ReadNested(indent, number, false));
                continue;
            }

            string content = text[2..].TrimStart(' ');
            int contentIndent = indent + text.Length - content.Length;
            lines[next] = (contentIndent, content, number);
            items.Add(ReadBlock(contentIndent));
        }

        return new GduYamlSequence(items, line);
    }

    private GduYamlMapping ReadMapping(int indent)
    {
        int line = lines[next].Number;
        List<GduYamlEntry> entries = [];
        while (next < lines.Count && lines[next].Indent == indent && !IsSequenceItem(lines[next].Text))
        {
            (int _, string text, int number) = lines[next];
            int keyEnd = KeyEnd(text, number);
            if (keyEnd < 0)
            {
                throw Syntax(number, "could not find expected ':'");
            }

            string key = ((GduYamlScalar)ReadInline(text[..keyEnd].TrimEnd(), number)).Text;
            string value = text[(keyEnd + 1)..].Trim();
            next++;
            entries.Add(new GduYamlEntry(key, number, value.Length > 0 ? ReadInline(value, number) : ReadNested(indent, number, true)));
        }

        if (next < lines.Count && lines[next].Indent > indent)
        {
            throw Syntax(lines[next].Number, "mapping values are not allowed in this context");
        }

        return new GduYamlMapping(entries, line);
    }

    private GduYamlNode ReadNested(int indent, int number, bool sequenceMayAlign)
    {
        if (next < lines.Count && lines[next].Indent > indent)
        {
            return ReadBlock(lines[next].Indent);
        }

        bool alignedSequence = sequenceMayAlign && next < lines.Count && lines[next].Indent == indent && IsSequenceItem(lines[next].Text);
        return alignedSequence ? ReadSequence(indent) : new GduYamlScalar("", false, number);
    }

    private static int KeyEnd(string text, int number)
    {
        if (text[0] is '"' or '\'')
        {
            int close = ClosingQuote(text, 0, number);
            return close + 1 < text.Length && text[close + 1] == ':' && IsValueSeparator(text, close + 2) ? close + 1 : -1;
        }

        if (text[0] is '[' or '{')
        {
            return -1;
        }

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

    private static int ClosingQuote(string text, int open, int number)
    {
        char quote = text[open];
        for (int index = open + 1; index < text.Length; index++)
        {
            if (text[index] == '\\' && quote == '"')
            {
                index++;
            }
            else if (text[index] == quote && !(quote == '\'' && index + 1 < text.Length && text[index + 1] == '\''))
            {
                return index;
            }
            else if (text[index] == quote)
            {
                index++;
            }
        }

        throw Syntax(number, "found unexpected end of stream");
    }

    private static GduYamlNode ReadInline(string text, int number) => text[0] switch
    {
        '[' => new GduYamlSequence([.. FlowItems(text, ']', number).Select(item => ReadInline(item, number))], number),
        '{' => new GduYamlMapping([.. FlowItems(text, '}', number).Select(item => ReadFlowEntry(item, number))], number),
        _ => ReadScalar(text, number),
    };

    private static GduYamlEntry ReadFlowEntry(string item, int number)
    {
        int keyEnd = KeyEnd(item, number);
        if (keyEnd < 0)
        {
            throw Syntax(number, "did not find expected ',' or '}'");
        }

        string value = item[(keyEnd + 1)..].Trim();
        GduYamlNode node = value.Length > 0 ? ReadInline(value, number) : new GduYamlScalar("", false, number);
        return new GduYamlEntry(((GduYamlScalar)ReadInline(item[..keyEnd].TrimEnd(), number)).Text, number, node);
    }

    /// <summary>Splits a one-line flow collection into its items, on the commas outside quotes and brackets.</summary>
    private static List<string> FlowItems(string text, char close, int number)
    {
        if (!text.EndsWith(close))
        {
            throw Syntax(number, "did not find expected node content");
        }

        List<string> items = [];
        string inner = text[1..^1] + ",";
        int depth = 0;
        int start = 0;
        for (int index = 0; index < inner.Length; index++)
        {
            char character = inner[index];
            index = character is '"' or '\'' ? ClosingQuote(inner, index, number) : index;
            depth += DepthChange(character);
            if (character == ',' && depth == 0)
            {
                items.Add(inner[start..index].Trim());
                start = index + 1;
            }
        }

        if (items.Count > 0 && items[^1].Length == 0)
        {
            items.RemoveAt(items.Count - 1);
        }

        return items.Any(item => item.Length == 0) ? throw Syntax(number, "did not find expected node content") : items;
    }

    private static int DepthChange(char character) => character switch
    {
        '[' or '{' => 1,
        ']' or '}' => -1,
        _ => 0,
    };

    private static GduYamlScalar ReadScalar(string text, int number)
    {
        if (text[0] is not ('"' or '\''))
        {
            return new GduYamlScalar(text, false, number);
        }

        int close = ClosingQuote(text, 0, number);
        if (close != text.Length - 1)
        {
            throw Syntax(number, "did not find expected key");
        }

        string body = text[1..close];
        return new GduYamlScalar(text[0] == '\'' ? body.Replace("''", "'", StringComparison.Ordinal) : Unescape(body), true, number);
    }

    private static string Unescape(string body)
    {
        StringBuilder text = new();
        for (int index = 0; index < body.Length; index++)
        {
            char character = body[index];
            text.Append(character == '\\' && index + 1 < body.Length ? Escaped(body[++index]) : character);
        }

        return text.ToString();
    }

    private static char Escaped(char character) => character switch
    {
        'n' => '\n',
        't' => '\t',
        _ => character,
    };
}
