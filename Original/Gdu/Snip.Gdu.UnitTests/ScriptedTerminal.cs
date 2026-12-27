using System.Text;
using Snip.Gdu.Tui;
using Snip.TerminalDevices;

namespace Snip.Gdu;

/// <summary>
/// An 80 by 10 terminal that records what is written, and types its keys once the text they wait for has been shown. A step that names
/// the row it is for fails the test at once when another one is selected.
/// </summary>
internal sealed class ScriptedTerminal : ITerminalDevice
{
    // What stands before a row's name.
    private const char UsageBarEnd = '▏';

    private static readonly TimeSpan Rest = TimeSpan.FromMilliseconds(1);

    private readonly StringBuilder written = new();

    public string Written => written.ToString();

    public string WaitsFor { get; set; } = "Sorting";

    public string Keys { get; set; } = "q";

    /// <summary>What the name in the selected row has to be when <see cref="Keys"/> are typed; null for any row.</summary>
    public string? OnRow { get; set; }

    /// <summary>Gets the steps after that.</summary>
    public Queue<ScriptedStep> LaterSteps { get; } = [];

    /// <summary>Called before keys are typed.</summary>
    public Action BeforeKeys { get; set; } = () => { };

    public Exception? OpenFailure { get; set; }

    // The clock stands still: after a scan of three seconds the UI asks before it quits, so on a busy machine q would never end it.
    public TuiMachine Machine => new(() => OpenFailure is null ? this : throw OpenFailure, (_, _, _) => this, _ => null, IsWindows: true, new FixedTimeProvider(DateTimeOffset.UnixEpoch), RunBeside, null!, _ => { }, () => "/work");

    // On a thread of its own: side by side such tests can leave the thread pool none for the work they wait for.
    private static Task RunBeside(Action work) => Task.Factory.StartNew(work, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

    public void EnterRawMode()
    {
    }

    public void RestoreMode()
    {
    }

    public TerminalDeviceSize? ReadSize() => new(80, 10);

    public byte[] Read(TimeSpan timeout)
    {
        if (!Written.Contains(WaitsFor, StringComparison.Ordinal))
        {
            // Without a rest each of these tests keeps a processor busy, and side by side on a busy machine the scans they wait for hardly run.
            Thread.Sleep(Rest);
            return [];
        }

        if (OnRow is not null)
        {
            string selected = ShownScreen.SelectedRow(Written);
            Assert.AreEqual(OnRow, selected[(selected.LastIndexOf(UsageBarEnd) + 1)..], $"The keys are for the row {OnRow}, and this one is selected: {selected}");
        }

        BeforeKeys();
        byte[] typed = Encoding.UTF8.GetBytes(Keys);
        if (LaterSteps.TryDequeue(out ScriptedStep? next))
        {
            (WaitsFor, Keys, OnRow) = next;
        }
        else if (OnRow is not null)
        {
            // Typed again, they would be for whatever row is selected by then.
            (Keys, OnRow) = (string.Empty, null);
        }

        return typed;
    }

    public void Write(ReadOnlySpan<byte> bytes) => written.Append(Encoding.UTF8.GetString(bytes));

    public IDisposable WatchSize(Action sizeMayHaveChanged) => this;

    public void Dispose()
    {
    }
}
