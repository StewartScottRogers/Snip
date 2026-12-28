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
    public PagerVersionAnswer? AskVersion(string programName, string programPath)
    {
        using SpawnedProgram? program = TryStart(programName, programPath, ["--version"], start => start.Redirecting(input: true, output: true, error: true));
        if (program is null)
        {
            return null;
        }

        program.Input!.Close();
        StringWriter error = new();
        using StreamReader errorText = new(program.Error!, Utf8WithoutByteOrderMark);
        Thread errorReader = StartCopying(errorText, error);
        using StreamReader outputText = new(program.Output!, Utf8WithoutByteOrderMark);
        string output = outputText.ReadToEnd();
        errorReader.Join();
        program.Running.WaitForExit();
        return new PagerVersionAnswer(program.Running.ExitCode, output, error.ToString());
    }

    /// <inheritdoc/>
    public IPagerProcess? Start(PagerCommandLine commandLine, TextWriter output, TextWriter error, CancellationToken cancellation)
    {
        bool copiesOutput = !ReferenceEquals(output, Console.Out);
        bool copiesError = !ReferenceEquals(error, Console.Error);
        SpawnedProgram? started = TryStart(commandLine.ProgramName, commandLine.ProgramPath, commandLine.Arguments, start =>
        {
            PreparedStart piped = start.Redirecting(input: true, copiesOutput, copiesError);
            return commandLine.SetsLessCharset ? piped.WithVariable("LESSCHARSET", "UTF-8") : piped;
        });
        return started is SpawnedProgram program ? new SystemPagerProcess(program, copiesOutput ? output : null, copiesError ? error : null, cancellation) : null;
    }

    private static SpawnedProgram? TryStart(string programName, string programPath, IReadOnlyList<string> arguments, Func<PreparedStart, PreparedStart> prepare)
    {
        SideEffectGate.ThrowIfProgramRefused(programPath);
        if (ChildExitSignal.FindWaitRefusal(programPath) is not null
            || PagerProcessStart.For(programName, programPath, arguments, ProgramFileSystem.OfThisProcess) is not PreparedStart start)
        {
            return null;
        }

        try
        {
            return SpawnedProgram.Start(prepare(start));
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
    private static Thread StartCopyingOutput(Stream source, TextWriter destination)
    {
        if (destination is not StreamWriter writer)
        {
            return StartCopying(new StreamReader(source, Utf8WithoutByteOrderMark), destination);
        }

        Thread copier = new(() => CopyBytes(source, writer)) { IsBackground = true };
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
        private readonly SpawnedProgram program;
        private readonly TextWriter? error;
        private readonly StringWriter heldError = new();
        private readonly List<Thread> copiers = [];
        private readonly CancellationTokenRegistration killOnCancellation;

        public SystemPagerProcess(SpawnedProgram program, TextWriter? output, TextWriter? error, CancellationToken cancellation)
        {
            this.program = program;
            this.error = error;
            Input = new StreamWriter(program.Input!, Utf8WithoutByteOrderMark) { AutoFlush = true };
            if (output is not null)
            {
                copiers.Add(StartCopyingOutput(program.Output!, output));
            }

            if (error is not null)
            {
                // Held, because the command writes its own errors meanwhile.
                copiers.Add(StartCopying(new StreamReader(program.Error!, Utf8WithoutByteOrderMark), heldError));
            }

            killOnCancellation = cancellation.Register(() => program.Running.KillTree());
        }

        public TextWriter Input { get; }

        public void Dispose()
        {
            try
            {
                Input.Close();
            }
            catch (IOException)
            {
                // The pager has quit with text still on its way to it.
            }

            copiers.ForEach(copier => copier.Join());
            program.Running.WaitForExit();
            killOnCancellation.Dispose();
            error?.Write(heldError.ToString());
            program.Dispose();
        }
    }
}
