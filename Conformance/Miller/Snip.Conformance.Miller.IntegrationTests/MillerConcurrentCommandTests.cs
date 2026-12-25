using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.Versioning;
using Snip.Miller;

namespace Snip.Conformance.Miller;

/// <summary>
/// Commands of <c>snip data</c> on Windows, started while the same process starts another program (ADR-0453). mlr has nothing to compare
/// with. The other program is started at the moment when a copy of the command's pipe could reach it, and runs for a minute at most.
/// </summary>
[TestClass]
[OSCondition(OperatingSystems.Windows)]
[SupportedOSPlatform("windows")]
[TestCategory("Integration")]
public sealed class MillerConcurrentCommandTests
{
    private static readonly string Shell = Path.Join(Environment.SystemDirectory, "cmd.exe");

    [TestMethod]
    public void Start_AnotherProgramStartsMeanwhile_OutputEndsWithTheCommand()
    {
        using AnonymousPipeServerStream output = new(PipeDirection.In, HandleInheritability.None);
        using OtherProgram other = new();

        StartedProgram command = Start("echo a=2", new StandardHandles(null, output.ClientSafePipeHandle), other.StartOnAnotherThread);
        output.DisposeLocalCopyOfClientHandle();
        string text = new StreamReader(output).ReadToEnd();

        Assert.IsTrue(other.Runs, "The output ended only once the other program had.");
        Assert.AreEqual("a=2\r\n", text);
        Assert.IsTrue(command.WaitForEnd(Timeout.InfiniteTimeSpan));
    }

    [TestMethod]
    public void Start_AnotherProgramStartsMeanwhile_InputBreaksWithTheCommand()
    {
        using AnonymousPipeServerStream input = new(PipeDirection.Out, HandleInheritability.None);
        using OtherProgram other = new();

        StartedProgram command = Start("exit 0", new StandardHandles(input.ClientSafePipeHandle, null), other.StartOnAnotherThread);
        input.DisposeLocalCopyOfClientHandle();
        command.WaitForEnd(Timeout.InfiniteTimeSpan);

        Assert.ThrowsExactly<IOException>(() => input.WriteByte(0));
        Assert.IsTrue(other.Runs, "The input broke only once the other program had ended.");
    }

    /// <summary>The handle is one that this process keeps for its children, as a caller of the .NET API may.</summary>
    [TestMethod]
    public void Start_ProcessHasAnInheritableHandle_CommandDoesNotGetIt()
    {
        using AnonymousPipeServerStream callersPipe = new(PipeDirection.In, HandleInheritability.Inheritable);
        using AnonymousPipeServerStream input = new(PipeDirection.Out, HandleInheritability.None);

        // It runs until its input ends.
        StartedProgram command = Start("more", new StandardHandles(input.ClientSafePipeHandle, null), () => { });
        input.DisposeLocalCopyOfClientHandle();
        callersPipe.DisposeLocalCopyOfClientHandle();
        int read = callersPipe.ReadByte();
        bool hasEnded = command.WaitForEnd(TimeSpan.Zero);
        input.Dispose();

        Assert.AreEqual(-1, read);
        Assert.IsFalse(hasEnded);
        Assert.IsTrue(command.WaitForEnd(Timeout.InfiniteTimeSpan));
    }

    private static StartedProgram Start(string command, StandardHandles streams, Action beforeCommandStarts)
    {
        Dictionary<string, string?> environment = new() { ["SystemRoot"] = Environment.GetEnvironmentVariable("SystemRoot"), ["PATH"] = Environment.SystemDirectory };
        return WindowsCommandStart.Start(Shell, $"cmd /c {command}", environment, streams, beforeCommandStarts);
    }

    /// <summary>A program that <see cref="Process.Start()"/> starts, which gives it every inheritable handle of this process.</summary>
    private sealed class OtherProgram : IDisposable
    {
        private Process? process;

        public bool Runs => this.process is { HasExited: false };

        public void StartOnAnotherThread()
        {
            Thread starting = new(() => this.process = Process.Start(new ProcessStartInfo("ping", ["-n", "60", "127.0.0.1"])
            {
                UseShellExecute = false,
                CreateNoWindow = true,
            }));
            starting.Start();
            starting.Join();
        }

        public void Dispose()
        {
            if (this.process is not null)
            {
                this.process.Kill();
                this.process.Dispose();
            }
        }
    }
}
