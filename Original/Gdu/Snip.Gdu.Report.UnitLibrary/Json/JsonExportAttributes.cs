namespace Snip.Gdu.Report.Json;

/// <summary>The attributes gdu's JSON export writes, as <c>--output-attrs</c> selects them; the name is always written.</summary>
public sealed class JsonExportAttributes
{
    /// <summary>Every attribute gdu knows, in its own order.</summary>
    public static readonly IReadOnlyList<string> Known = ["name", "asize", "dsize", "shsize", "items", "mtime", "notreg", "ino", "dev"];

    private readonly HashSet<string>? _selected;

    private JsonExportAttributes(HashSet<string>? selected) => _selected = selected;

    /// <summary>Gets the selection of every attribute, gdu's default and its answer to an empty list.</summary>
    public static JsonExportAttributes All { get; } = new(null);

    /// <summary>Reads an <c>--output-attrs</c> list: comma-separated, each name trimmed, an empty list selecting all.</summary>
    /// <param name="list">The list as given.</param>
    /// <param name="attributes">The selection, when the list is valid.</param>
    /// <param name="error">gdu's message for the first unknown name (<c>unknown JSON output attribute "x"</c>), when it is not.</param>
    /// <returns>Whether the list is valid.</returns>
    public static bool TryParse(string list, out JsonExportAttributes? attributes, out string? error)
    {
        ArgumentNullException.ThrowIfNull(list);
        attributes = list.Length == 0 ? All : null;
        error = null;
        if (attributes is not null)
        {
            return true;
        }

        HashSet<string> selected = new(StringComparer.Ordinal);
        foreach (string name in list.Split(',').Select(name => name.Trim()))
        {
            if (!Known.Contains(name, StringComparer.Ordinal))
            {
                error = $"unknown JSON output attribute {GoQuotedText.Quote(name)}";
                return false;
            }

            selected.Add(name);
        }

        attributes = new JsonExportAttributes(selected);
        return true;
    }

    /// <summary>Tells whether the export writes an attribute.</summary>
    /// <param name="attribute">The attribute's name.</param>
    /// <returns>Whether it is selected.</returns>
    public bool Includes(string attribute) => _selected is null || _selected.Contains(attribute);
}
