using Snip.Gdu.Tui.Processes;

namespace Snip.Gdu.Tui;

/// <summary>Starts nothing: records what it was asked and gives a set result.</summary>
internal sealed class FakeChildProcesses : IChildProcesses
{
    public List<(string How, ChildProcessRequest Request)> Requests { get; } = [];

    public ChildProcessResult Result { get; set; } = new(null);

    /// <summary>Called when a program is asked for.</summary>
    public Action OnRequest { get; set; } = () => { };

    /// <summary>The programs <see cref="Find"/> finds, by name.</summary>
    public Dictionary<string, string> Programs { get; } = [];

    public ChildProcessResult RunOnTerminal(ChildProcessRequest request) => Record("on terminal", request);

    public ChildProcessResult Run(ChildProcessRequest request) => Record("run", request);

    public ChildProcessResult Start(ChildProcessRequest request) => Record("start", request);

    public string? Find(string name) => Programs.GetValueOrDefault(name);

    private ChildProcessResult Record(string how, ChildProcessRequest request)
    {
        Requests.Add((how, request));
        OnRequest();
        return Result;
    }
}
