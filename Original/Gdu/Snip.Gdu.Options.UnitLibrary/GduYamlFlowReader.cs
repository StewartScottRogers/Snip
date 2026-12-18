namespace Snip.Gdu.Options;

/// <summary>
/// Reads one flow collection on one line of a config file: <c>[a, "b", [c]]</c> or
/// <c>{a: 1, b}</c>, nested to any depth, with a trailing comma allowed and a <c>key: value</c>
/// item of a sequence read as a one-entry mapping, as yaml.v3 does. Errors carry yaml.v3's texts
/// and marks.
/// </summary>
internal sealed class GduYamlFlowReader
{
    private const string FlowIndicators = ",[]{}";

    private readonly string text;
    private readonly int number;
    private int position;

    private GduYamlFlowReader(string text, int number, int start)
    {
        this.text = text;
        this.number = number;
        position = start;
    }

    /// <summary>
    /// Reads the collection opening at <paramref name="start"/> of line <paramref name="number"/>;
    /// returns it, and in <paramref name="end"/> the index just past its closing bracket.
    /// </summary>
    public static GduYamlNode Read(string text, int number, int start, out int end)
    {
        GduYamlFlowReader reader = new(text, number, start);
        GduYamlNode node = reader.ReadCollection();
        end = reader.position;
        return node;
    }

    private bool AtEnd => position >= text.Length;

    private GduYamlNode ReadCollection()
    {
        bool sequence = text[position] == '[';
        char close = sequence ? ']' : '}';
        position++;
        List<GduYamlEntry> entries = [];
        List<GduYamlNode> items = [];
        SkipSpaces();
        while (!TryClose(close))
        {
            ReadMember(sequence, items, entries);
            SkipSpaces();
            if (TryClose(close))
            {
                break;
            }

            ReadComma(close);
        }

        return sequence ? new GduYamlSequence(items, number) : new GduYamlMapping(entries, number);
    }

    private void ReadMember(bool sequence, List<GduYamlNode> items, List<GduYamlEntry> entries)
    {
        if (AtValueEnd())
        {
            int problemLine = AtEnd ? GduYamlSyntaxException.StreamEnd : number;
            throw GduYamlSyntaxException.Parser("did not find expected node content", number, problemLine);
        }

        GduYamlNode node = ReadNode();
        if (!sequence)
        {
            entries.Add(ReadEntryValue(node));
            return;
        }

        bool pair = node is GduYamlScalar && AtPairColon();
        items.Add(pair ? new GduYamlMapping([ReadEntryValue(node)], number) : node);
    }

    /// <summary>Reads the <c>: value</c> after a key, if any; a key with none has a null value.</summary>
    private GduYamlEntry ReadEntryValue(GduYamlNode key)
    {
        string keyText = key is GduYamlScalar scalar ? scalar.Text : "";
        SkipSpaces();
        if (!AtPairColon())
        {
            return new GduYamlEntry(keyText, number, Null());
        }

        position++;
        SkipSpaces();
        return new GduYamlEntry(keyText, number, AtValueEnd() ? Null() : ReadNode());
    }

    /// <summary>Whether no node starts here: the line ended, or a comma or closing bracket comes first.</summary>
    private bool AtValueEnd() => AtEnd || ",]}".Contains(text[position], StringComparison.Ordinal);

    private void ReadComma(char close)
    {
        if (AtEnd || text[position] != ',')
        {
            int problemLine = AtEnd ? GduYamlSyntaxException.StreamEnd : number;
            throw GduYamlSyntaxException.Parser($"did not find expected ',' or '{close}'", number, problemLine);
        }

        position++;
        SkipSpaces();
    }

    private GduYamlNode ReadNode()
    {
        char first = text[position];
        if (first is '[' or '{')
        {
            return ReadCollection();
        }

        return GduYamlQuoted.IsQuote(first) ? ReadQuoted() : ReadPlain();
    }

    private GduYamlScalar ReadQuoted()
    {
        int open = position;
        int close = GduYamlQuoted.ClosingQuote(text, open);
        if (close < 0)
        {
            throw GduYamlSyntaxException.Scanner("found unexpected end of stream", number, GduYamlSyntaxException.StreamEnd);
        }

        position = close + 1;
        return new GduYamlScalar(GduYamlQuoted.Unquote(text, open, close), true, number);
    }

    /// <summary>A plain scalar ends at a flow indicator or at a <c>:</c> followed by a space, an indicator or the line's end.</summary>
    private GduYamlScalar ReadPlain()
    {
        int start = position;
        while (!AtEnd && !FlowIndicators.Contains(text[position], StringComparison.Ordinal) && !AtPairColon())
        {
            position++;
        }

        return new GduYamlScalar(text[start..position].TrimEnd(), false, number);
    }

    private bool AtPairColon()
    {
        if (AtEnd || text[position] != ':')
        {
            return false;
        }

        return position + 1 >= text.Length || text[position + 1] == ' ' || FlowIndicators.Contains(text[position + 1], StringComparison.Ordinal);
    }

    private bool TryClose(char close)
    {
        if (AtEnd || text[position] != close)
        {
            return false;
        }

        position++;
        return true;
    }

    private void SkipSpaces()
    {
        while (!AtEnd && text[position] == ' ')
        {
            position++;
        }
    }

    private GduYamlScalar Null() => new("", false, number);
}
