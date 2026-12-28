using Snip.Miller.Formats.Abstractions;

namespace Snip.Miller.Formats.Recutils;

/// <summary>
/// Splits recutils input into stanzas as mlr 6.24.0 does: lines end at a line feed, whatever <c>--irs</c> says, without the
/// carriage return before it; empty lines end a stanza, and more of them, or ones before the first line, mean nothing.
/// </summary>
/// <param name="settings">The resolved settings; only the comment handling applies.</param>
internal sealed class RecutilsStanzas(ReaderSettings settings)
{
    /// <summary>Splits the input lazily.</summary>
    /// <param name="input">The input.</param>
    /// <returns>The stanzas.</returns>
    /// <exception cref="MillerFormatException">A line is longer than a .NET string can be.</exception>
    public IEnumerable<RecutilsStanza> Of(TextReader input)
    {
        List<string> comments = [];
        List<string> data = [];
        foreach (string line in RecordTextSplitter.Split(input, "\n"))
        {
            if (this.Ends(line, comments, data))
            {
                yield return new RecutilsStanza(comments, data);
                comments = [];
                data = [];
            }
        }

        if (data.Count > 0 || comments.Count > 0)
        {
            yield return new RecutilsStanza(comments, data);
        }
    }

    /// <summary>Tells whether a line ends the stanza, which an empty one does once it has a line; any other line is taken into it.</summary>
    private bool Ends(string line, List<string> comments, List<string> data)
    {
        if (this.IsComment(line))
        {
            this.KeepComment(line, comments);
            return false;
        }

        if (line.Length == 0)
        {
            return data.Count > 0;
        }

        data.Add(line);
        return false;
    }

    private bool IsComment(string line) =>
        settings.Comments != CommentHandling.None && line.StartsWith(settings.CommentPrefix, StringComparison.Ordinal);

    private void KeepComment(string line, List<string> comments)
    {
        if (settings.Comments == CommentHandling.Pass)
        {
            comments.Add(line);
        }
    }
}
