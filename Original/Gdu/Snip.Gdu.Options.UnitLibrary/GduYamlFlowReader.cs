namespace Snip.Gdu.Options;

/// <summary>
/// Reads one flow collection on one line of a config file: <c>[a, "b", [c]]</c> or
/// <c>{a: 1, b}</c>, nested as deep as yaml.v3 takes, with a trailing comma allowed and a
/// <c>key: value</c> item of a sequence read as a one-entry mapping, as yaml.v3 does. Errors carry
/// yaml.v3's texts and marks. The open collections are kept in a list, not on the call stack (ADR-0266).
/// </summary>
internal sealed class GduYamlFlowReader
{
    private const string FlowIndicators = ",[]{}";

    private readonly string text;
    private readonly int number;
    private readonly Stack<OpenCollection> open = new();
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

    /// <summary>
    /// Reads the collection that opens here with every node inside it. Each step reads one more node
    /// of the innermost open collection: a whole one goes into the collection around it, and a
    /// collection that opens gives none yet.
    /// </summary>
    private GduYamlNode ReadCollection()
    {
        GduYamlNode? whole = Open();
        while (whole is null || open.Count > 0)
        {
            OpenCollection innermost = open.Peek();
            whole = whole is null ? ReadMemberOrClose(innermost) : Take(innermost, whole);
        }

        return whole;
    }

    /// <summary>Opens the collection whose bracket is here; returns null, as it is not whole yet.</summary>
    private GduYamlNode? Open()
    {
        if (open.Count == GduYamlReader.MaximumDepth)
        {
            throw GduYamlReader.DepthError(0, number);
        }

        open.Push(new OpenCollection(text[position] == '['));
        position++;
        SkipSpaces();
        return null;
    }

    private GduYamlNode? ReadMemberOrClose(OpenCollection collection)
    {
        if (IsAt(collection.Closing))
        {
            position++;
            return open.Pop().ToNode(number);
        }

        if (AtValueEnd())
        {
            int problemLine = AtEnd ? GduYamlSyntaxException.StreamEnd : number;
            throw GduYamlSyntaxException.Parser("did not find expected node content", number, problemLine);
        }

        return ReadNode();
    }

    /// <summary>Puts <paramref name="node"/> into <paramref name="collection"/> as an item, a key or a key's value; returns the scalar value after a key, if any.</summary>
    private GduYamlNode? Take(OpenCollection collection, GduYamlNode node)
    {
        if (collection.Key is string key)
        {
            collection.AddEntry(key, node, number);
        }
        else if (collection.IsSequence && !(node is GduYamlScalar && AtPairColon()))
        {
            collection.Items.Add(node);
        }
        else
        {
            return ReadEntryValue(collection, node is GduYamlScalar scalar ? scalar.Text : "");
        }

        EndMember(collection);
        return null;
    }

    /// <summary>Reads the <c>: value</c> after a key, if any; a key with none has a null value.</summary>
    private GduYamlNode? ReadEntryValue(OpenCollection collection, string key)
    {
        SkipSpaces();
        if (AtPairColon())
        {
            position++;
            SkipSpaces();
            if (!AtValueEnd())
            {
                collection.Key = key;
                return ReadNode();
            }
        }

        collection.AddEntry(key, new GduYamlScalar("", false, number), number);
        EndMember(collection);
        return null;
    }

    /// <summary>Reads the comma after a member, unless the collection closes there.</summary>
    private void EndMember(OpenCollection collection)
    {
        SkipSpaces();
        if (!IsAt(collection.Closing))
        {
            ReadComma(collection.Closing);
        }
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

    /// <summary>Reads the scalar here, or opens the collection here and returns null.</summary>
    private GduYamlNode? ReadNode()
    {
        char first = text[position];
        if (first is '[' or '{')
        {
            return Open();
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

    private bool IsAt(char character) => !AtEnd && text[position] == character;

    private void SkipSpaces()
    {
        while (!AtEnd && text[position] == ' ')
        {
            position++;
        }
    }

    /// <summary>A sequence or mapping whose closing bracket has not been read.</summary>
    private sealed class OpenCollection(bool isSequence)
    {
        private readonly List<GduYamlEntry> entries = [];

        public bool IsSequence => isSequence;

        public char Closing => isSequence ? ']' : '}';

        public List<GduYamlNode> Items { get; } = [];

        /// <summary>The key whose value is read next, or null when an item or a key is.</summary>
        public string? Key { get; set; }

        /// <summary>Adds an entry; in a sequence, as an item that is a one-entry mapping.</summary>
        public void AddEntry(string key, GduYamlNode value, int number)
        {
            Key = null;
            GduYamlEntry entry = new(key, number, value);
            if (isSequence)
            {
                Items.Add(new GduYamlMapping([entry], number));
            }
            else
            {
                entries.Add(entry);
            }
        }

        public GduYamlNode ToNode(int number) => isSequence ? new GduYamlSequence(Items, number) : new GduYamlMapping(entries, number);
    }
}
