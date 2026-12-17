using System.Text;
using Snip.Fzf.Query;

namespace Snip.Fzf.Filter;

/// <summary>Runs the filter on text input and returns what it printed, with NUL shown as <c>@</c>.</summary>
internal static class FzfFilterRun
{
    /// <summary>The input of Fzf.md's Filter mode table, one candidate per line.</summary>
    public const string TableInput = "src/main.rs\nsrc/sub/lib.rs\ndocs/readme.md\ndata.json\nMain.go\n";

    public static async Task<(int ExitCode, string Output)> RunAsync(string input, string query, FzfFilterSettings? settings = null, FzfQuerySettings? querySettings = null)
    {
        using MemoryStream source = new(Encoding.UTF8.GetBytes(input));
        using MemoryStream printed = new();
        FzfQuery parsed = FzfQuery.Parse(query, (querySettings ?? new FzfQuerySettings()) with { WithPositions = true });

        int exitCode = await FzfFilter.RunAsync(source, printed, parsed, query, settings ?? new FzfFilterSettings(), CancellationToken.None);

        return (exitCode, Encoding.UTF8.GetString(printed.ToArray()).Replace('\0', '@'));
    }
}
