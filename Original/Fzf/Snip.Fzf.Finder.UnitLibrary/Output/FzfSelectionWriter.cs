using System.Text;
using Snip.Fzf.Actions.Selection;
using Snip.Fzf.Options;
using Snip.Fzf.Session.Items;

namespace Snip.Fzf.Finder.Output;

/// <summary>
/// Writes what a finder that ended prints, as fzf 0.76.0's <c>output</c> does (<c>src/terminal.go</c>, MIT): the query, the
/// key pressed, the lines <c>print(...)</c> queued, then the picked items as the headless filter prints them.
/// </summary>
/// <param name="output">Standard output.</param>
/// <param name="options">The options that decide what is printed: <c>--print-query</c>, <c>--expect</c> and <c>--print0</c>.</param>
internal sealed class FzfSelectionWriter(Stream output, FzfOptions options)
{
    /// <summary>Writes the lines, each ended by a line feed, or NUL under <c>--print0</c>.</summary>
    /// <param name="request">How the finder ended.</param>
    /// <param name="queuedLines">The lines <c>print(...)</c> queued, printed only when the finder accepted or had nothing to accept.</param>
    /// <param name="cancellationToken">Cancels the writing.</param>
    /// <returns>A task that ends when everything is written.</returns>
    public async ValueTask WriteAsync(FzfExitRequest request, IReadOnlyList<string> queuedLines, CancellationToken cancellationToken)
    {
        using MemoryStream lines = new();
        foreach (string line in request.LinesBeforeItems(options.PrintQuery, options.Expect.Count > 0))
        {
            WriteLine(lines, Encoding.UTF8.GetBytes(line));
        }

        foreach (string line in request.Kind is FzfExitKind.Accepted or FzfExitKind.NoMatch ? queuedLines : [])
        {
            WriteLine(lines, Encoding.UTF8.GetBytes(line));
        }

        foreach (FzfSessionItem item in request.Items)
        {
            WriteLine(lines, item.FilterItem.Printed);
        }

        await output.WriteAsync(lines.GetBuffer().AsMemory(0, (int)lines.Length), cancellationToken);
        await output.FlushAsync(cancellationToken);
    }

    private void WriteLine(MemoryStream lines, byte[] line)
    {
        lines.Write(line);
        lines.WriteByte(options.Print0 ? (byte)0 : (byte)'\n');
    }
}
