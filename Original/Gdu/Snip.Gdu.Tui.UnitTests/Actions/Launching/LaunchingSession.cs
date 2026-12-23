using System.Text.Json;
using Snip.Gdu.Report.Json;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Loading;
using Snip.Gdu.Tui.Processes;

namespace Snip.Gdu.Tui.Actions.Launching;

/// <summary>A session on a fake machine of either kind that runs one action, and tells when the terminal was given back.</summary>
internal sealed class LaunchingSession
{
    public LaunchingSession(bool isWindows, GduTuiOptions? options = null)
    {
        Session = new TuiSession(options ?? new GduTuiOptions(), Fake.Machine with { IsWindows = isWindows }, TryLendTerminal);
        Fake.ChildProcesses.OnRequest = () => WasTerminalLentToChild = IsTerminalLent;
    }

    public FakeMachine Fake { get; } = new();

    public TuiSession Session { get; }

    public bool WasTerminalLentToChild { get; private set; }

    public int TimesLent { get; private set; }

    public bool IsTerminalLent { get; private set; }

    public IReadOnlyList<(string How, ChildProcessRequest Request)> Started => Fake.ChildProcesses.Requests;

    public LaunchingSession Showing(params string[] paths)
    {
        Session.List(new TreeLoadResult(FixtureTree.Scan(paths), null));
        return this;
    }

    /// <summary>Lists an imported export of one directory with one file in it: any names, for either system.</summary>
    public LaunchingSession ShowingExport(string directory, string file)
    {
        string json = $"[1,2,{{\"progname\":\"gdu\",\"progver\":\"v6.0.0\",\"timestamp\":1}},[{{\"name\":{Quoted(directory)}}},{{\"name\":{Quoted(file)},\"asize\":5,\"dsize\":5}}]]";
        Session.List(new TreeLoadResult(JsonAnalysisReader.Read(json, Session.Machine.IsWindows).Root, null));
        return this;
    }

    public LaunchingSession Run(IKeyAction action)
    {
        action.Run(Session);
        return this;
    }

    public LaunchingSession Press(KeyPress key)
    {
        Session.Press(key);
        return this;
    }

    /// <summary>The frame's text with every run of spaces and dialog lines joined to one space.</summary>
    public string Shown() => string.Join(' ', SessionDriver.Rows(Session.Draw(200, 30)).SelectMany(row => row.Split([' ', '║'], StringSplitOptions.RemoveEmptyEntries)));

    private static string Quoted(string text) => JsonSerializer.Serialize(text);

    private bool TryLendTerminal(Action work)
    {
        TimesLent++;
        IsTerminalLent = true;
        work();
        IsTerminalLent = false;
        return true;
    }
}
