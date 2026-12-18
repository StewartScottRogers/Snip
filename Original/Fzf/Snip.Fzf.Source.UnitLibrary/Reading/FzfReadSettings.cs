using Snip.Fzf.Options;

namespace Snip.Fzf.Source.Reading;

/// <summary>
/// How <see cref="FzfStreamSource"/> splits a stream into records and hands them on in chunks, as fzf 0.76.0's
/// <c>Reader.feed</c> (<c>src/reader.go</c>) and <c>ChunkList</c> do.
/// </summary>
public sealed record FzfReadSettings
{
    /// <summary>The most records one chunk holds: fzf's <c>chunkSize</c>.</summary>
    public const int DefaultChunkSize = 1024;

    /// <summary>How long a record may wait before its chunk is handed on: fzf's <c>readerPollIntervalMin</c>.</summary>
    public static readonly TimeSpan DefaultPublishInterval = TimeSpan.FromMilliseconds(10);

    /// <summary>Gets the byte that ends a record: a newline, or NUL under <c>--read0</c>.</summary>
    public byte Delimiter { get; init; } = (byte)'\n';

    /// <summary>
    /// Gets a value indicating whether a carriage return before the delimiter is dropped. fzf drops it on Windows
    /// only, and never under <c>--read0</c> (measured: <c>printf 'a\r\n'</c> through <c>fzf -f ''</c> prints
    /// <c>a\n</c> on Windows and <c>a\r\n</c> on Linux).
    /// </summary>
    public bool TrimsCarriageReturn { get; init; }

    /// <summary>Gets a value indicating whether every chunk is held until the stream ends (<c>--sync</c>).</summary>
    public bool HoldsUntilEnd { get; init; }

    /// <summary>Gets the most records one chunk holds; a full chunk is handed on at once.</summary>
    public int ChunkSize
    {
        get;
        init
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            field = value;
        }
    } = DefaultChunkSize;

    /// <summary>Gets how long the oldest record not yet handed on may wait for its chunk to fill.</summary>
    public TimeSpan PublishInterval
    {
        get;
        init
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(value, TimeSpan.Zero);
            field = value;
        }
    } = DefaultPublishInterval;

    /// <summary>The settings fzf reads standard input with on this operating system.</summary>
    /// <param name="options">The parsed options; <c>--read0</c> and <c>--sync</c> are read.</param>
    /// <returns>The settings.</returns>
    public static FzfReadSettings FromOptions(FzfOptions options) => FromOptions(options, OperatingSystem.IsWindows());

    /// <summary>The settings fzf reads standard input with, on Windows or elsewhere.</summary>
    /// <param name="options">The parsed options; <c>--read0</c> and <c>--sync</c> are read.</param>
    /// <param name="onWindows">Whether fzf runs on Windows, where a carriage return before a newline is dropped.</param>
    /// <returns>The settings.</returns>
    public static FzfReadSettings FromOptions(FzfOptions options, bool onWindows)
    {
        ArgumentNullException.ThrowIfNull(options);
        return new FzfReadSettings
        {
            Delimiter = options.Read0 ? (byte)0 : (byte)'\n',
            TrimsCarriageReturn = onWindows && !options.Read0,
            HoldsUntilEnd = options.Sync,
        };
    }
}
