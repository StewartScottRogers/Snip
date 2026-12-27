using System.Text;

namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>Records each command and hands back a fake process; a program named in <see cref="Unstartable"/> fails to start.</summary>
internal sealed class FakeChildProcessStarter : IChildProcessStarter
{
    public List<ChildProcessCommand> Started { get; } = [];

    public HashSet<string> Unstartable { get; } = [];

    public ChildProcessStartException? Refusal { get; init; }

    public string Output { get; init; } = "output\n";

    public string StandardError { get; init; } = string.Empty;

    public int ExitCode { get; init; }

    public FakeChildProcess? Last { get; private set; }

    public IChildProcess Start(ChildProcessCommand command)
    {
        Started.Add(command);
        if (Refusal is not null)
        {
            throw Refusal;
        }

        if (Unstartable.Contains(command.Program))
        {
            throw new ChildProcessStartException("No such file or directory (os error 2)");
        }

        Last = new FakeChildProcess(Encoding.UTF8.GetBytes(Output), Encoding.UTF8.GetBytes(StandardError), ExitCode);
        return Last;
    }
}

/// <summary>A process that has written its output and exits with the code given.</summary>
internal sealed class FakeChildProcess(byte[] output, byte[] standardError, int exitCode) : IChildProcess
{
    public Stream StandardOutput { get; } = new MemoryStream(output);

    public int WaitCount { get; private set; }

    public bool IsDisposed { get; private set; }

    public int CloseOutputAndWaitForExit()
    {
        WaitCount++;
        return exitCode;
    }

    public byte[] ReadStandardError() => standardError;

    public void Dispose() => IsDisposed = true;
}
