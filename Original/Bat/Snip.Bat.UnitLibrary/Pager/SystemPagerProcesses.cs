using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using Snip.ProgramStart;
using Snip.SideEffects;

namespace Snip.Bat.Pager;

/// <summary>
/// Starts pagers as real child processes. A pager writes straight to the process's own standard output and error when those
/// are what the command writes to, so that less can take over the terminal; otherwise (a pipe or file, the .NET API, the MCP
/// server) what it writes is copied to the command's writers, standard error once the pager has ended.
/// </summary>
// Excluded from coverage (ADR-0008): it needs a real child process, which only an Integration test may start.
// BatPagerDifferentialTests (Snip.Conformance.Bat.IntegrationTests) runs it; everything that needs no process lives elsewhere.
[ExcludeFromCodeCoverage(Justification = "Needs a real child process; covered by Snip.Conformance.Bat.IntegrationTests (ADR-0008).")]
internal sealed class SystemPagerProcesses : IPagerProcesses
{
    private const UnixFileMode AnyExecute = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;

    private static readonly UTF8Encoding Utf8WithoutByteOrderMark = new(encoderShouldEmitUTF8Identifier: false);

    /// <inheritdoc/>
    public bool IsProgram(string path) =>
        File.Exists(path) && (OperatingSystem.IsWindows() || (File.GetUnixFileMode(path) & AnyExecute) != UnixFileMode.None);

    /// <inheritdoc/>
    public bool IsTerminal(TextWriter output) => ReferenceEquals(output, Console.Out) && !Console.IsOutputRedirected;

    /// <inheritdoc/>
    public PagerVersionAnswer? AskVersion(string programPath)
    {
        using Process? process = TryStart(programPath, ["--version"], start =>
        {
            start.RedirectStandardInput = true;
            start.RedirectStandardOutput = true;
            start.RedirectStandardError = true;
            start.StandardOutputEncoding = Utf8WithoutByteOrderMark;
            start.StandardErrorEncoding = Utf8WithoutByteOrderMark;
        });
        if (process is null)
        {
            return null;
        }

        process.StandardInput.Close();
        StringWriter error = new();
        Thread errorReader = StartCopying(process.StandardError, error);
        string output = process.StandardOutput.ReadToEnd();
        errorReader.Join();
        process.WaitForExit();
        return new PagerVersionAnswer(process.ExitCode, output, error.ToString());
    }

    /// <inheritdoc/>
    public IPagerProcess? Start(PagerCommandLine commandLine, TextWriter output, TextWriter error, CancellationToken cancellation)
    {
        bool copiesOutput = !ReferenceEquals(output, Console.Out);
        bool copiesError = !ReferenceEquals(error, Console.Error);
        Process? started = TryStart(commandLine.ProgramPath, commandLine.Arguments, start =>
        {
            start.RedirectStandardInput = true;
            start.RedirectStandardOutput = copiesOutput;
            start.RedirectStandardError = copiesError;
            start.StandardInputEncoding = Utf8WithoutByteOrderMark;
            start.StandardOutputEncoding = copiesOutput ? Utf8WithoutByteOrderMark : null;
            start.StandardErrorEncoding = copiesError ? Utf8WithoutByteOrderMark : null;
            if (commandLine.SetsLessCharset)
            {
                start.Environment["LESSCHARSET"] = "UTF-8";
            }
        });
        return started is Process process ? new SystemPagerProcess(process, copiesOutput ? output : null, copiesError ? error : null, cancellation) : null;
    }

    private static Process? TryStart(string programPath, IReadOnlyList<string> arguments, Action<ProcessStartInfo> prepare)
    {
        SideEffectGate.ThrowIfProgramRefused(programPath);
        if (ChildExitSignal.FindWaitRefusal(programPath) is not null
            || PagerProcessStart.For(programPath, arguments, ProgramFileSystem.OfThisProcess) is not ProcessStartInfo start)
        {
            return null;
        }

        prepare(start);
        try
        {
            return Process.Start(start);
        }
        catch (Win32Exception)
        {
            return null;
        }
    }

    private static Thread StartCopying(TextReader source, TextWriter destination)
    {
        Thread copier = new(() => Copy(source, destination)) { IsBackground = true };
        copier.Start();
        return copier;
    }

    // The bytes the pager writes stay as they are where the command's output has bytes (ADR-0426).
    private static Thread StartCopyingOutput(StreamReader source, TextWriter destination)
    {
        if (destination is not StreamWriter writer)
        {
            return StartCopying(source, destination);
        }

        Thread copier = new(() => CopyBytes(source.BaseStream, writer)) { IsBackground = true };
        copier.Start();
        return copier;
    }

    private static void CopyBytes(Stream source, StreamWriter destination)
    {
        try
        {
            destination.Flush();
            source.CopyTo(destination.BaseStream);
        }
        catch (IOException)
        {
            source.Dispose(); // Whoever read the output has gone; closing the pipe tells the pager so.
        }
    }

    private static void Copy(TextReader source, TextWriter destination)
    {
        char[] buffer = new char[8192];
        int read;
        try
        {
            while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
            {
                destination.Write(buffer, 0, read);
            }
        }
        catch (IOException)
        {
            source.Dispose(); // Whoever read the output has gone; closing the pipe tells the pager so.
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Needs a real child process; covered by Snip.Conformance.Bat.IntegrationTests (ADR-0008).")]
    private sealed class SystemPagerProcess : IPagerProcess
    {
        private readonly Process process;
        private readonly TextWriter? error;
        private readonly StringWriter heldError = new();
        private readonly List<Thread> copiers = [];
        private readonly CancellationTokenRegistration killOnCancellation;

        public SystemPagerProcess(Process process, TextWriter? output, TextWriter? error, CancellationToken cancellation)
        {
            this.process = process;
            this.error = error;
            if (output is not null)
            {
                copiers.Add(StartCopyingOutput(process.StandardOutput, output));
            }

            if (error is not null)
            {
                copiers.Add(StartCopying(process.StandardError, heldError)); // Held, because the command writes its own errors meanwhile.
            }

            killOnCancellation = cancellation.Register(() => process.Kill(entireProcessTree: true));
        }

        public TextWriter Input => process.StandardInput;

        public void Dispose()
        {
            try
            {
                process.StandardInput.Close();
            }
            catch (IOException)
            {
                // The pager has quit with text still on its way to it.
            }

            copiers.ForEach(copier => copier.Join());
            process.WaitForExit();
            killOnCancellation.Dispose();
            error?.Write(heldError.ToString());
            process.Dispose();
        }
    }
}
