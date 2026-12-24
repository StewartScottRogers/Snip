using Snip.Ripgrep.Matcher;

namespace Snip.Ripgrep.Searcher.Search;

/// <summary>How <see cref="LineSearcher"/> reads and reports one file or stream: ripgrep's search options.</summary>
public sealed record SearcherOptions
{
    /// <summary>The most characters that fit in one .NET string, and so the most bytes that are sure to when they are decoded.</summary>
    public const int LongestText = 0x3FFFFFDF;

    /// <summary>The 64 KiB ripgrep reads at a time; binary detection sees one read at a time.</summary>
    public const int DefaultBufferCapacity = 64 * 1024;

    /// <summary>Lines printed after each match (<c>-A</c>, or <c>-C</c>).</summary>
    public int AfterContext { get; init; }

    /// <summary>Lines printed before each match (<c>-B</c>, or <c>-C</c>).</summary>
    public int BeforeContext { get; init; }

    /// <summary>Print every line, the unselected ones as context (<c>--passthru</c>).</summary>
    public bool Passthru { get; init; }

    /// <summary>The most selected lines reported (<c>-m/--max-count</c>); null for no limit.</summary>
    public long? MaxCount { get; init; }

    /// <summary>Stop at the first unselected line after a selected one (<c>--stop-on-nonmatch</c>).</summary>
    public bool StopOnNonmatch { get; init; }

    /// <summary>What a NUL byte does.</summary>
    public BinaryDetection BinaryDetection { get; init; }

    /// <summary>Look for a NUL only in the first read and never convert one, as ripgrep does when it memory-maps a file named on the command line. The input must then tell its length.</summary>
    public bool DetectBinaryInFirstBufferOnly { get; init; }

    /// <summary>The encoding the bytes are read in (<c>-E/--encoding</c>).</summary>
    public SearchEncoding Encoding { get; init; } = SearchEncoding.Auto;

    /// <summary>The most bytes read from the file or stream (<c>--max-bytes</c>); null for no limit.</summary>
    public long? MaxBytes { get; init; }

    /// <summary>What to do before each read of the input, which may wait for ever; null for nothing.</summary>
    public Action? BeforeRead { get; init; }

    /// <summary>The byte that ends a line: a NUL for <c>--null-data</c>, otherwise a line feed.</summary>
    public LineTerminator LineTerminator { get; init; }

    /// <summary>How many bytes one read asks for.</summary>
    public int BufferCapacity { get; init; } = DefaultBufferCapacity;

    /// <summary>The most bytes searched as one text, where a match may cross lines.</summary>
    public int WholeTextLimit { get; init; } = LongestText;
}
