using System.Text;
using Snip.Fzf.Query;

namespace Snip.Fzf.Filter;

/// <summary>Runs the filter on text input and returns what it printed, with NUL shown as <c>@</c>.</summary>
internal static class FzfFilterRun
{
    /// <summary>The input of Fzf.md's Filter mode table, one candidate per line.</summary>
    public const string TableInput = "src/main.rs\nsrc/sub/lib.rs\ndocs/readme.md\ndata.json\nMain.go\n";

    public static async Task<(int ExitCode, string Output)> RunAsync(
        string input, string query, FzfFilterSettings? settings = null, FzfQuerySettings? querySettings = null, int pieceSize = int.MaxValue)
    {
        using PiecewiseStream source = new(Encoding.UTF8.GetBytes(input), pieceSize);
        using StringWriter printed = new();
        FzfQuery parsed = FzfQuery.Parse(query, (querySettings ?? new FzfQuerySettings()) with { WithPositions = true });

        int exitCode = await FzfFilter.RunAsync(source, printed, parsed, query, settings ?? new FzfFilterSettings(), CancellationToken.None);

        return (exitCode, printed.ToString().Replace('\0', '@'));
    }

    /// <summary>An input that gives at most so many bytes at each read, as a pipe can.</summary>
    private sealed class PiecewiseStream(byte[] bytes, int pieceSize) : MemoryStream(bytes)
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            base.ReadAsync(buffer[..Math.Min(buffer.Length, pieceSize)], cancellationToken);
    }
}
