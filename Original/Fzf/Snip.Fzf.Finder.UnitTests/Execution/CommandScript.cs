using System.Text;
using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Finder.Execution;

/// <summary>Runs commands as a test says, by the text after the shell's <c>-c</c>, and notes them.</summary>
internal sealed class CommandScript : IFzfProcessRunner
{
    private readonly Lock gate = new();
    private readonly List<FzfProcessRequest> requests = [];
    private readonly List<string> ended = [];

    /// <summary>Gets or sets what a command does; it ends at once with exit code 0 unless told otherwise.</summary>
    public Func<string, CancellationToken, Task<FzfProcessResult>> OnRun { get; set; } = (_, _) => Task.FromResult(FzfProcessResult.Exited(0));

    public IReadOnlyList<FzfProcessRequest> Requests => Read(requests);

    /// <summary>Gets the commands that have gone, in that order.</summary>
    public IReadOnlyList<string> Ended => Read(ended);

    public IEnumerable<string> Commands => Requests.Select(TextOf);

    public static string TextOf(FzfProcessRequest request) => request.CommandLine.Arguments[^1];

    /// <summary>A command that prints lines and ends.</summary>
    public static Task<FzfProcessResult> Printing(params string[] lines) => Task.FromResult(FzfProcessResult.Exited(0, string.Concat(lines.Select(line => line + "\n"))));

    /// <summary>A command that runs until it is killed.</summary>
    public static async Task<FzfProcessResult> UntilKilledAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        return FzfProcessResult.Exited(0);
    }

    public async Task<FzfProcessResult> RunAsync(FzfProcessRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (gate)
        {
            requests.Add(request);
        }

        try
        {
            FzfProcessResult result = await OnRun(TextOf(request), cancellationToken);
            if (request.StandardOutputReader is not null)
            {
                await request.StandardOutputReader(new MemoryStream(Encoding.UTF8.GetBytes(result.StandardOutputText)), cancellationToken);
            }

            return result;
        }
        finally
        {
            lock (gate)
            {
                ended.Add(TextOf(request));
            }
        }
    }

    private T[] Read<T>(List<T> list)
    {
        lock (gate)
        {
            return [.. list];
        }
    }
}
