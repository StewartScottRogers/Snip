namespace Snip.Miller.Help;

/// <summary>Reads an embedded help text file, in which a line <c>=== name</c> starts the entry of that name.</summary>
internal static class MillerHelpAsset
{
    private const string EntryMark = "\n=== ";

    /// <summary>Reads a file's entries.</summary>
    /// <param name="name">The file's name under <c>Assets/</c>, without its extension.</param>
    /// <returns>Each entry's name and its text, whose lines all end in a line feed, in the file's order.</returns>
    public static IReadOnlyList<KeyValuePair<string, string>> Read(string name)
    {
        using Stream stream = typeof(MillerHelpAsset).Assembly.GetManifestResourceStream($"Snip.Miller.Help.Assets.{name}.txt")!;
        using StreamReader reader = new(stream);

        // A checkout may turn the line feeds into CRLF; mlr writes a line feed on every platform.
        string text = "\n" + reader.ReadToEnd().Replace("\r\n", "\n", StringComparison.Ordinal);
        return [.. text[..^1].Split(EntryMark).Skip(1).Select(ReadEntry)];
    }

    // The split, and the end of the file, took the line feed of the entry's last line.
    private static KeyValuePair<string, string> ReadEntry(string entry)
    {
        int nameEnd = entry.IndexOf('\n', StringComparison.Ordinal);
        return new(entry[..nameEnd], entry[(nameEnd + 1)..] + "\n");
    }
}
