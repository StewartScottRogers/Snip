namespace Snip.Fd.Exec;

/// <summary>A launcher that records each command line and answers with a chosen outcome.</summary>
internal sealed class RecordingCommandLauncher(Func<IReadOnlyList<string>, FdCommandOutcome> answer) : IFdCommandLauncher
{
    private readonly Lock gate = new();
    private readonly List<string> launched = [];

    public IReadOnlyList<string> Launched
    {
        get
        {
            lock (gate)
            {
                return [.. launched];
            }
        }
    }

    public Task<FdCommandOutcome> LaunchAsync(IReadOnlyList<string> commandLine, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            launched.Add(string.Join(' ', commandLine));
        }

        return Task.FromResult(answer(commandLine));
    }
}
