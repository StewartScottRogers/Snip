using Snip.Miller.Records;

namespace Snip.Miller.Formats.Json;

/// <summary>A map or an array that <see cref="JsonValueWriter"/> has begun to write: its brackets, the text between its items, and the item it is at.</summary>
internal sealed class JsonCollectionWriting
{
    private const string IndentOfOneLevel = "  ";

    private readonly MillerMap? map;
    private readonly IReadOnlyList<MillerValue> elements;
    private readonly int count;
    private readonly bool stacked;
    private readonly int depth;
    private int written;

    /// <summary>Initializes a new instance of the <see cref="JsonCollectionWriting"/> class.</summary>
    /// <param name="value">The map or the array.</param>
    /// <param name="stacked">Whether a map that is not empty, or an array that holds a map or an array, spans lines.</param>
    /// <param name="depth">How many maps and arrays hold it, which sets the indentation.</param>
    public JsonCollectionWriting(MillerValue value, bool stacked, int depth)
    {
        this.map = value.Kind == MillerValueKind.Map ? value.MapValue : null;
        this.elements = this.map is null ? value.ArrayValue : [];
        this.count = this.map?.Count ?? this.elements.Count;
        this.stacked = stacked && (this.map is null ? this.elements.Any(JsonValueWriter.IsCollection) : this.count > 0);
        this.depth = depth;
    }

    /// <summary>Writes the opening bracket.</summary>
    /// <param name="output">Where the text goes.</param>
    public void WriteStart(TextWriter output) => output.Write(this.map is null ? '[' : '{');

    /// <summary>Writes what comes before the next item: the comma, the line start and, in a map, the key.</summary>
    /// <param name="writeName">Writes a key as a JSON string.</param>
    /// <param name="output">Where the text goes.</param>
    /// <returns>The item's value, still to be written, or <see langword="null"/> when every item was written.</returns>
    public MillerValue? NextItem(Action<string, TextWriter> writeName, TextWriter output)
    {
        if (this.written == this.count)
        {
            return null;
        }

        output.Write(this.written == 0 ? string.Empty : this.stacked ? "," : ", ");
        this.StartLine(this.depth + 1, output);
        int index = this.written++;
        if (this.map is null)
        {
            return this.elements[index];
        }

        string name = this.map.Names[index];
        writeName(name, output);
        output.Write(": ");
        return this.map.Get(name);
    }

    /// <summary>Writes the closing bracket, on a line of its own when the collection spans lines.</summary>
    /// <param name="output">Where the text goes.</param>
    public void WriteEnd(TextWriter output)
    {
        this.StartLine(this.depth, output);
        output.Write(this.map is null ? ']' : '}');
    }

    private void StartLine(int indent, TextWriter output)
    {
        if (!this.stacked)
        {
            return;
        }

        output.Write('\n');
        for (int level = 0; level < indent; level++)
        {
            output.Write(IndentOfOneLevel);
        }
    }
}
