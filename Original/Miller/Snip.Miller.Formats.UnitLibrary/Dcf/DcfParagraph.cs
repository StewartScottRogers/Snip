using System.Text;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Dcf;

/// <summary>One paragraph of a control file as it is read: its field names in the order of their lines, and each name's value.</summary>
internal sealed class DcfParagraph
{
    /// <summary>The fields mlr 6.24.0 reads as arrays of the parts between commas; the case of each name counts.</summary>
    private static readonly HashSet<string> ListFieldNames = new(StringComparer.Ordinal)
    {
        "Depends", "Pre-Depends", "Recommends", "Suggests", "Enhances", "Breaks", "Conflicts", "Replaces",
        "Build-Depends", "Build-Depends-Indep", "Build-Conflicts", "Build-Conflicts-Indep", "Built-Using",
    };

    private readonly List<string> names = [];
    private readonly Dictionary<string, StringBuilder> values = new(StringComparer.Ordinal);

    /// <summary>Gets a value indicating whether a line has named a field.</summary>
    public bool HasFields => this.names.Count > 0;

    /// <summary>Adds a field's line. A name given before takes this value in each place it was given.</summary>
    /// <param name="name">The field's name.</param>
    /// <param name="value">The text after the colon, trimmed.</param>
    public void AddField(string name, string value)
    {
        this.names.Add(name);
        this.values[name] = new StringBuilder(value);
    }

    /// <summary>
    /// Adds a continuation line to the last field's value, which from then on ends in a line feed. Before the first field there is
    /// nothing to continue, and the line is dropped.
    /// </summary>
    /// <param name="text">The line without its first blank and its trailing ones; a lone <c>.</c> is already an empty line.</param>
    /// <exception cref="MillerFormatException">The value would be longer than a .NET string can be.</exception>
    public void Continue(string text)
    {
        if (!this.HasFields)
        {
            return;
        }

        StringBuilder value = RecordTextLimit.CheckRoom(this.values[this.names[^1]], text.Length + 2, RecordTextLimit.LongestText);
        if (value.Length > 0 && value[^1] != '\n')
        {
            value.Append('\n');
        }

        value.Append(text).Append('\n');
    }

    /// <summary>Gives the paragraph as a record. No value's type is inferred: each is a string, or an array of strings.</summary>
    /// <param name="settings">What a repeated name does.</param>
    /// <returns>The record.</returns>
    public MillerMap ToRecord(ReaderSettings settings)
    {
        Dictionary<string, string> texts = this.values.ToDictionary(pair => pair.Key, pair => pair.Value.ToString(), StringComparer.Ordinal);
        MillerMap record = new();
        foreach (string name in this.names)
        {
            settings.PutField(record, name, FieldValue(name, texts[name]));
        }

        return record;
    }

    private static MillerValue FieldValue(string name, string text) => ListFieldNames.Contains(name)
        ? MillerValue.FromArray([.. text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(MillerValue.FromString)])
        : MillerValue.FromString(text);
}
