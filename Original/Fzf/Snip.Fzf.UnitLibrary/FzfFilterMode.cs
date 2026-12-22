using System.Text;
using Snip.Command.Abstractions;
using Snip.Fzf.Filter;
using Snip.Fzf.Options;
using Snip.Fzf.Query;

namespace Snip.Fzf;

/// <summary>
/// fzf's headless mode, <c>-f</c>/<c>--filter</c>: maps the parsed options to the query and filter settings,
/// ranks standard input's lines against the filter query and prints the matches.
/// </summary>
internal static class FzfFilterMode
{
    /// <summary>Tells whether the options ask for what this mode does: a filter query.</summary>
    /// <param name="options">The parsed options.</param>
    /// <returns><see langword="true"/> when <see cref="RunAsync"/> can answer them.</returns>
    public static bool Handles(FzfOptions options) => options.Filter is not null;

    /// <summary>Runs the filter: reads standard input whole, ranks it and writes the matches to standard output.</summary>
    /// <param name="options">Options <see cref="Handles"/> accepts.</param>
    /// <param name="invocation">Standard input, output and cancellation. The bytes under a <see cref="StreamReader"/> and a <see cref="StreamWriter"/> are read and written as they are, valid UTF-8 or not.</param>
    /// <returns>fzf's exit code: 0 when something matched, 1 when nothing did.</returns>
    public static async Task<int> RunAsync(FzfOptions options, SnipInvocation invocation)
    {
        string queryText = options.Filter!;
        FzfQuery query = FzfQuery.Parse(queryText, FzfQuerySettings.From(options));
        Stream input = await OpenBytesAsync(invocation.Input, invocation.Cancellation).ConfigureAwait(false);
        using MemoryStream output = new();
        int exitCode = await FzfFilter.RunAsync(input, output, query, queryText, FzfFilterSettings.From(options), invocation.Cancellation).ConfigureAwait(false);
        await WriteBytesAsync(invocation.Output, output.GetBuffer().AsMemory(0, (int)output.Length), invocation.Cancellation).ConfigureAwait(false);
        return exitCode;
    }

    // The console host reads a byte stream, which holds the bytes its reader would replace; the other hosts give text.
    private static async Task<Stream> OpenBytesAsync(TextReader reader, CancellationToken cancellation) =>
        reader is StreamReader { BaseStream: Stream bytes }
            ? bytes
            : new MemoryStream(Encoding.UTF8.GetBytes(await reader.ReadToEndAsync(cancellation).ConfigureAwait(false)));

    private static async Task WriteBytesAsync(TextWriter writer, ReadOnlyMemory<byte> printed, CancellationToken cancellation)
    {
        if (writer is StreamWriter { BaseStream: Stream bytes })
        {
            // What the host has already written goes first.
            await writer.FlushAsync(cancellation).ConfigureAwait(false);
            await bytes.WriteAsync(printed, cancellation).ConfigureAwait(false);
            await bytes.FlushAsync(cancellation).ConfigureAwait(false);
            return;
        }

        await writer.WriteAsync(Encoding.UTF8.GetString(printed.Span)).ConfigureAwait(false);
        await writer.FlushAsync(cancellation).ConfigureAwait(false);
    }
}
