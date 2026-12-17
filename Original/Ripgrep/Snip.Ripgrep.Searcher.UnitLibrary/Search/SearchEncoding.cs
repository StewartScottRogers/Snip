using System.Text;

namespace Snip.Ripgrep.Searcher.Search;

/// <summary>The encoding <c>-E/--encoding</c> names, and whether a byte-order mark overrides it.</summary>
public sealed class SearchEncoding
{
    private static readonly char[] AsciiWhitespace = ['\t', '\n', '\f', '\r', ' '];

    private SearchEncoding(string name, Encoding? encoding, bool sniffsByteOrderMark)
    {
        Name = name;
        Encoding = encoding;
        SniffsByteOrderMark = sniffsByteOrderMark;
    }

    /// <summary>The default: a UTF-8 or UTF-16 byte-order mark picks the encoding, and bytes without one are searched as they are.</summary>
    public static SearchEncoding Auto { get; } = new("auto", null, sniffsByteOrderMark: true);

    /// <summary><c>-E none</c>: the bytes are searched as they are, a byte-order mark included.</summary>
    public static SearchEncoding None { get; } = new("none", null, sniffsByteOrderMark: false);

    /// <summary>The encoding's name: <c>auto</c>, <c>none</c>, or the WHATWG name of the encoding a label names.</summary>
    public string Name { get; }

    /// <summary>The encoding the bytes are transcoded from to UTF-8; null when they are searched as they are (UTF-8 is never transcoded).</summary>
    internal Encoding? Encoding { get; }

    /// <summary>Whether a UTF-8 or UTF-16 byte-order mark at the start overrides <see cref="Encoding"/>.</summary>
    internal bool SniffsByteOrderMark { get; }

    /// <summary>Reads an <c>-E/--encoding</c> value: <c>auto</c>, <c>none</c> or a WHATWG encoding label, in any case and with surrounding ASCII white space.</summary>
    /// <param name="label">The value given.</param>
    /// <returns>The encoding it names.</returns>
    /// <exception cref="UnknownEncodingException">The label names no encoding ripgrep knows.</exception>
    public static SearchEncoding FromLabel(string label)
    {
        ArgumentNullException.ThrowIfNull(label);
        string key = label.Trim(AsciiWhitespace).ToLowerInvariant();
        return key switch
        {
            "auto" => Auto,
            "none" => None,
            _ => FromWhatwgLabel(key) ?? throw new UnknownEncodingException(label),
        };
    }

    private static SearchEncoding? FromWhatwgLabel(string key) =>
        EncodingLabels.Find(key) is { } named ? new SearchEncoding(named.Name, named.Encoding, sniffsByteOrderMark: true) : null;
}
