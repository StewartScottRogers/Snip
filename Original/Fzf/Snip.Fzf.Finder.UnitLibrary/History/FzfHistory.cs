using System.Buffers;
using System.Globalization;
using System.Text;
using Snip.Fzf.Actions.History;
using Snip.Fzf.Options;

namespace Snip.Fzf.Finder.History;

/// <summary>
/// The queries of the <c>--history</c> file, one per line, translated from fzf 0.76.0's <c>src/history.go</c> (MIT). The file is
/// read once; each query added writes back what was read, so lines another program added meanwhile are lost, as in fzf.
/// </summary>
internal sealed class FzfHistory : IFzfHistoryService
{
    private const int DefaultMaximum = 1000;
    private const byte LineFeed = (byte)'\n';

    private readonly string path;
    private readonly IFzfHistoryFiles files;
    private readonly List<byte[]> entries;
    private readonly Dictionary<int, string> edits = [];
    private int position;

    private FzfHistory(string path, IFzfHistoryFiles files, List<byte[]> entries)
    {
        this.path = path;
        this.files = files;
        this.entries = entries;
        position = entries.Count;
    }

    /// <summary>Gets how many entries are kept in the file when a query is added; more can be read and walked.</summary>
    public int Maximum { get; private init; } = DefaultMaximum;

    /// <summary>
    /// Opens the history the options ask for. As in fzf every <c>--history</c> is opened, and created when missing, even when a
    /// later one or <c>--no-history</c> replaces it.
    /// </summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="files">The disk.</param>
    /// <returns>The last history opened, or <see langword="null"/> without one.</returns>
    /// <exception cref="FzfHistoryException">A file cannot be read or created.</exception>
    public static FzfHistory? Open(FzfOptions options, IFzfHistoryFiles files)
    {
        int maximum = options.InteractiveSettings.GetValueOrDefault("history-size") is string size
            ? int.Parse(size, CultureInfo.InvariantCulture)
            : DefaultMaximum;
        FzfHistory? history = null;
        foreach ((string name, string? value) in options.InteractiveOrder)
        {
            history = name switch
            {
                "history" => Open(value!, maximum, files),
                "no-history" => null,
                _ => history,
            };
        }

        return history;
    }

    /// <summary>Opens a history file, creating it when it is missing.</summary>
    /// <param name="path">The path as given.</param>
    /// <param name="maximum">How many entries the file keeps when a query is added.</param>
    /// <param name="files">The disk.</param>
    /// <returns>The history, at the query being typed.</returns>
    /// <exception cref="FzfHistoryException">The file cannot be read or created.</exception>
    public static FzfHistory Open(string path, int maximum, IFzfHistoryFiles files) =>
        new(path, files, EntriesOf(files.Read(path) ?? Create(path, files))) { Maximum = maximum };

    /// <inheritdoc/>
    public string StepBack(string query) => StepTo(Math.Max(0, position - 1), query);

    /// <inheritdoc/>
    public string StepForward(string query) => StepTo(Math.Min(entries.Count, position + 1), query);

    /// <summary>
    /// Adds a query to the end of the file and drops the oldest entries over <see cref="Maximum"/>. An empty query is not added; one
    /// equal to the last entry is. A file that cannot be written is left as it is without a word, as fzf ignores the error.
    /// </summary>
    /// <param name="query">The query the finder ended with.</param>
    public void Add(string query)
    {
        if (query.Length == 0)
        {
            return;
        }

        byte[][] kept = [.. entries.Append(Encoding.UTF8.GetBytes(query)).TakeLast(Maximum)];
        try
        {
            files.Write(path, [.. kept.SelectMany(entry => entry.Append(LineFeed))]);
        }
        catch (FzfHistoryException)
        {
            // fzf drops this error too.
        }
    }

    private static byte[] Create(string path, IFzfHistoryFiles files)
    {
        files.Write(path, []);
        return [];
    }

    // Empty lines count as entries, except at either end of the file.
    private static List<byte[]> EntriesOf(ReadOnlySpan<byte> contents)
    {
        List<byte[]> entries = [];
        ReadOnlySpan<byte> lines = contents.Trim(LineFeed);
        if (!lines.IsEmpty)
        {
            foreach (Range line in lines.Split(LineFeed))
            {
                entries.Add(lines[line].ToArray());
            }
        }

        return entries;
    }

    private string StepTo(int target, string query)
    {
        edits[position] = query;
        position = target;
        return edits.TryGetValue(position, out string? edited) ? edited : TextOf(entries[position]);
    }

    // Go reads each byte that is not UTF-8 as its own replacement character; .NET's decoder would merge some.
    private static string TextOf(ReadOnlySpan<byte> entry)
    {
        StringBuilder text = new();
        while (!entry.IsEmpty)
        {
            bool isValid = Rune.DecodeFromUtf8(entry, out Rune character, out int size) == OperationStatus.Done;
            text.Append(character.ToString());
            entry = entry[(isValid ? size : 1)..];
        }

        return text.ToString();
    }
}
