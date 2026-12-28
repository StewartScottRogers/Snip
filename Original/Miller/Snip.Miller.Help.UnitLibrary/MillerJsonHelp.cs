using System.Text.Json;

namespace Snip.Miller.Help;

/// <summary>
/// What mlr 6.24.0's <c>help</c> prints as JSON (<c>--as-json</c>, <c>MLR_HELP_JSON</c>): the catalogue of its verbs, DSL
/// functions, main flags and keywords, entries of it, or its index. Both documents are copied from the pinned mlr's output.
/// </summary>
public static class MillerJsonHelp
{
    private static readonly string[] TruthyValues = ["1", "true", "True", "TRUE", "yes", "Yes", "YES"];

    /// <summary>The catalogue's array for each topic: its own name, or that without its final s.</summary>
    private static readonly Dictionary<string, string> KindsByTopic = new[] { "verbs", "functions", "flags", "keywords" }
        .SelectMany(kind => new[] { (Topic: kind, Kind: kind), (Topic: kind[..^1], Kind: kind) })
        .ToDictionary(pair => pair.Topic, pair => pair.Kind, StringComparer.Ordinal);

    private static readonly string Catalog = ReadAsset("Catalog");

    private static readonly string Index = ReadAsset("CatalogIndex");

    private static readonly JsonElement CatalogRoot = Parse(Catalog);

    /// <summary>Tells whether a value of <c>MLR_HELP_JSON</c> asks for JSON.</summary>
    /// <param name="value">The variable's value, or <see langword="null"/> when it is not set.</param>
    /// <returns><see langword="true"/> for the values mlr takes as true.</returns>
    public static bool IsAskedForBy(string? value) => TruthyValues.Contains(value);

    /// <summary>
    /// Gives what <c>mlr help</c> prints as JSON. <c>--index</c> anywhere gives the index; no word gives the whole catalogue;
    /// <c>verb</c>, <c>function</c>, <c>flag</c> or <c>keyword</c> (or its plural) gives an array of the entries named after
    /// it, without those that do not exist, or of every entry of that kind when none is named.
    /// </summary>
    /// <param name="words">The words after <c>help</c>, without <c>--as-json</c>.</param>
    /// <returns>Standard output's text and the exit code: 1, with mlr's message as the text, for any other topic.</returns>
    public static (string Text, int ExitCode) Answer(IReadOnlyList<string> words)
    {
        ArgumentNullException.ThrowIfNull(words);
        if (words.Contains("--index"))
        {
            return (Index, 0);
        }

        if (words.Count == 0)
        {
            return (Catalog, 0);
        }

        return KindsByTopic.TryGetValue(words[0], out string? kind)
            ? (Array(Entries(kind, [.. words.Skip(1)])), 0)
            : (Unsupported(words[0]), 1);
    }

    private static string Unsupported(string topic) =>
        $"mlr help --as-json: unsupported topic \"{topic}\".\n" +
        "Supported: (no topic) for the full catalog, or one of: verb, function, flag, keyword.\n" +
        "With --index: lightweight name+summary list across all catalog items.\n";

    private static IEnumerable<JsonElement> Entries(string kind, string[] names)
    {
        JsonElement.ArrayEnumerator entries = CatalogRoot.GetProperty(kind).EnumerateArray();
        return names.Length == 0
            ? entries
            : names.SelectMany(name => entries.Where(entry => IsNamed(entry, name)).Take(1));
    }

    // A main flag also answers to its other spellings.
    private static bool IsNamed(JsonElement entry, string name) =>
        entry.GetProperty("name").ValueEquals(name)
        || (entry.TryGetProperty("alt_names", out JsonElement others) && others.EnumerateArray().Any(other => other.ValueEquals(name)));

    // An entry's text in the catalogue is indented one level (two spaces) deeper than in an array of its own.
    private static string Array(IEnumerable<JsonElement> entries)
    {
        string[] texts = [.. entries.Select(entry => "  " + entry.GetRawText().Replace("\n  ", "\n", StringComparison.Ordinal))];
        return texts.Length == 0 ? "[]\n" : $"[\n{string.Join(",\n", texts)}\n]\n";
    }

    private static JsonElement Parse(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    // A checkout may turn the line feeds into CRLF; mlr writes a line feed on every platform.
    private static string ReadAsset(string name)
    {
        using Stream stream = typeof(MillerJsonHelp).Assembly.GetManifestResourceStream($"Snip.Miller.Help.Assets.{name}.json")!;
        using StreamReader reader = new(stream);
        return reader.ReadToEnd().Replace("\r\n", "\n", StringComparison.Ordinal);
    }
}
