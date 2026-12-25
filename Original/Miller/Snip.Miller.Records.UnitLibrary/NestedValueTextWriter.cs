using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Miller.Records;

/// <summary>
/// Writes a map or an array as Miller's multi-line JSON: two spaces a level, an array of scalars on one line. The
/// collections being written are on the heap, not the call stack, so a value of any depth can be written. Keys and scalars
/// have the run's <see cref="MillerRunColours"/>, as in mlr.
/// </summary>
/// <param name="widestIndentation">The most spaces to indent a line by; the rest are counted, not written.</param>
/// <param name="capacity">How many characters to make room for at first.</param>
internal sealed class NestedValueTextWriter(int widestIndentation, int capacity = 16)
{
    private const string ShortEscaped = "\"\\\b\f\n\r\t";

    private static readonly string[] ShortEscapes = ["\\\"", "\\\\", "\\b", "\\f", "\\n", "\\r", "\\t"];

    private static readonly Regex JsonNumber = new(@"^-?(0|[1-9][0-9]*)(\.[0-9]+)?([eE][+-]?[0-9]+)?\z", RegexOptions.CultureInvariant);

    private readonly Stack<OpenCollection> open = new();

    private readonly MillerTextColours? colours = MillerRunColours.Current;

    /// <summary>Gets the text written.</summary>
    public StringBuilder Text { get; } = new(capacity);

    /// <summary>Gets how many spaces of indentation were left out.</summary>
    public long OmittedIndentation { get; private set; }

    /// <summary>Tells whether a value is a map or an array.</summary>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> for a map or an array.</returns>
    public static bool IsCollection(MillerValue value) => value.Kind is MillerValueKind.Map or MillerValueKind.Array;

    /// <summary>Writes a value.</summary>
    /// <param name="value">The value.</param>
    /// <exception cref="MillerAbsentTextException">It holds an absent.</exception>
    public void Write(MillerValue value)
    {
        this.WriteScalarOrStart(value);
        while (this.open.TryPeek(out OpenCollection? innermost))
        {
            if (innermost.Written == innermost.Count)
            {
                this.WriteEnd(innermost);
            }
            else
            {
                this.WriteScalarOrStart(this.StartItem(innermost));
            }
        }
    }

    private void WriteScalarOrStart(MillerValue value)
    {
        if (!IsCollection(value))
        {
            this.WriteScalar(value);
            return;
        }

        OpenCollection collection = new(value);
        this.Text.Append(collection.Map is null ? '[' : '{');
        this.open.Push(collection);
    }

    private void WriteScalar(MillerValue value)
    {
        this.Text.Append(this.colours?.ValueStart);
        if (IsText(value))
        {
            this.WriteQuoted(value.OutputText);
        }
        else
        {
            this.Text.Append(UnquotedText(value));
        }

        this.EndColour();
    }

    private void WriteName(string name)
    {
        this.Text.Append(this.colours?.NameStart);
        this.WriteQuoted(name);
        this.EndColour();
    }

    private void EndColour() => this.Text.Append(this.colours is null ? null : MillerTextColours.Reset);

    private MillerValue StartItem(OpenCollection collection)
    {
        int index = collection.Written++;
        if (collection.SpansLines)
        {
            this.Text.Append(index == 0 ? "\n" : ",\n");
            this.Indent(this.open.Count);
        }
        else
        {
            this.Text.Append(index == 0 ? string.Empty : ", ");
        }

        if (collection.Map is null)
        {
            return collection.Elements[index];
        }

        string name = collection.Map.Names[index];
        this.WriteName(name);
        this.Text.Append(": ");
        return collection.Map.Get(name);
    }

    private void WriteEnd(OpenCollection collection)
    {
        this.open.Pop();
        if (collection.SpansLines)
        {
            this.Text.Append('\n');
            this.Indent(this.open.Count);
        }

        this.Text.Append(collection.Map is null ? ']' : '}');
    }

    private void Indent(int levels)
    {
        int width = 2 * levels;
        int written = Math.Min(width, widestIndentation);
        this.Text.Append(' ', written);
        this.OmittedIndentation += width - written;
    }

    private void WriteQuoted(string text)
    {
        this.Text.Append('"');
        foreach (char character in text)
        {
            int shortEscape = ShortEscaped.IndexOf(character);
            if (shortEscape >= 0)
            {
                this.Text.Append(ShortEscapes[shortEscape]);
            }
            else if (character < ' ')
            {
                this.Text.Append("\\u").Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
            }
            else
            {
                this.Text.Append(character);
            }
        }

        this.Text.Append('"');
    }

    private static bool IsText(MillerValue value) => value.Kind is MillerValueKind.String or MillerValueKind.Empty or MillerValueKind.Bytes;

    private static string UnquotedText(MillerValue value) => value.Kind switch
    {
        MillerValueKind.Int or MillerValueKind.Float => NumberText(value),
        MillerValueKind.Absent => throw new MillerAbsentTextException(),
        _ => value.OutputText,
    };

    // A number read as 0x1F, +3, .5 or 1. is written as JSON writes its value; -0 is an int, so it is written 0.
    private static string NumberText(MillerValue value)
    {
        if (value.Kind == MillerValueKind.Float)
        {
            string text = value.OutputText;
            return JsonNumber.IsMatch(text) ? text : MillerNumberFormatter.FormatFloat(value.FloatValue);
        }

        return JsonNumber.IsMatch(value.OutputText) && value.OutputText != "-0" ? value.OutputText : MillerNumberFormatter.FormatInt(value.IntValue);
    }

    /// <summary>A map or an array begun and not yet ended.</summary>
    private sealed class OpenCollection
    {
        public OpenCollection(MillerValue value)
        {
            this.Map = value.Kind == MillerValueKind.Map ? value.MapValue : null;
            this.Elements = this.Map is null ? value.ArrayValue : [];
            this.Count = this.Map?.Count ?? this.Elements.Count;
            this.SpansLines = this.Map is null ? this.Elements.Any(IsCollection) : this.Count > 0;
        }

        public MillerMap? Map { get; }

        public IReadOnlyList<MillerValue> Elements { get; }

        public int Count { get; }

        public bool SpansLines { get; }

        public int Written { get; set; }
    }
}
