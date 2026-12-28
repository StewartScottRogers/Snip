using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
using Snip.ProgramStart;
using Snip.SideEffects;
using Snip.UnixPaths;

namespace Snip.Gdu.Tui.Processes;

/// <summary>Starts real processes, each only once <see cref="SideEffectGate"/> allows it.</summary>
[ExcludeFromCodeCoverage(Justification = "Starts real child processes, which a unit test may not; finding the program is GoProgramSearch in Snip.ProgramStart, which is tested.")]
internal sealed class SystemChildProcesses : IChildProcesses
{
    private readonly GoProgramSearch search = new(ProgramFileSystem.OfThisProcess);

    /// <inheritdoc/>
    public string? Find(string name) => search.Find(name).Path;

    /// <inheritdoc/>
    public ChildProcessResult RunOnTerminal(ChildProcessRequest request) => RunAndWait(request, isOnTerminal: true);

    /// <inheritdoc/>
    public ChildProcessResult Run(ChildProcessRequest request) => RunAndWait(request, isOnTerminal: false);

    /// <inheritdoc/>
    public ChildProcessResult Start(ChildProcessRequest request)
    {
        if (FailureToFind(request, out string path) is string failure)
        {
            return new ChildProcessResult(failure);
        }

        // The null device and not pipes, which break when snip ends and with them a program still writing to them.
        using SafeFileHandle nowhere = OpenNullDevice();
        return StartOf(request, path, [nowhere, nowhere, nowhere], out SpawnedProgram? program) is string refusal
            ? new ChildProcessResult(refusal)
            : LetGo(program!);
    }

    private static ChildProcessResult LetGo(SpawnedProgram program)
    {
        program.Dispose();
        return new ChildProcessResult(null);
    }

    // The program sees its name as given, as under gdu; .NET's Process would give it the path it was found at.
    private ChildProcessResult RunAndWait(ChildProcessRequest request, bool isOnTerminal)
    {
        if (FailureToFind(request, out string path) is string failure)
        {
            return new ChildProcessResult(failure);
        }

        if (ChildExitSignal.FindWaitRefusal(request.Program) is string unwaitable)
        {
            return new ChildProcessResult(unwaitable);
        }

        // Output that is thrown away goes to the null device, as Go gives it, so that nothing is waited for but the program.
        using SafeFileHandle? nowhere = request.DiscardsOutput ? OpenNullDevice() : null;
        bool isRead = !isOnTerminal && !request.DiscardsOutput;
        if (StartOf(request, path, [null, nowhere, nowhere], out SpawnedProgram? started, !isOnTerminal, isRead) is string refusal)
        {
            return new ChildProcessResult(refusal);
        }

        using SpawnedProgram program = started!;

        // Both at once and beside the input, so that no full pipe holds the program up.
        Task output = isRead ? program.Output!.CopyToAsync(Stream.Null) : Task.CompletedTask;
        Task<string> errors = isRead ? ReadLinesAsync(program.Error!) : Task.FromResult(string.Empty);
        if (program.Input is Stream input)
        {
            SendInput(input, request.Input);
        }

        program.Running.WaitForExit();
        output.GetAwaiter().GetResult();
        return new ChildProcessResult(FailureOf(program.Running.ExitCode), errors.GetAwaiter().GetResult());
    }

    private static SafeFileHandle OpenNullDevice() =>
        File.OpenHandle(OperatingSystem.IsWindows() ? "NUL" : "/dev/null", FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);

    // Why it did not start, in gdu's words, or null and the started program.
    private static string? StartOf(
        ChildProcessRequest request, string path, IReadOnlyList<SafeHandle?> streams, out SpawnedProgram? program, bool redirectsInput = false, bool redirectsOutput = false)
    {
        program = null;
        if (SideEffectGate.FindProgramRefusal(request.Program) is string refusal)
        {
            return refusal;
        }

        try
        {
            PreparedStart start = ChildStart.For(request, path, OperatingSystem.IsWindows());
            program = SpawnedProgram.Start(start.WithStreams(streams).Redirecting(redirectsInput, redirectsOutput, redirectsOutput));
            return null;
        }
        catch (ArgumentException)
        {
            // A NUL in the command line or a variable, which Go refuses too.
            return $"fork/exec {path}: invalid argument";
        }
        catch (Win32Exception exception)
        {
            return FailureText(path, exception.NativeErrorCode);
        }
    }

    private static async Task<string> ReadLinesAsync(Stream stream)
    {
        using StreamReader reader = new(stream, Encoding.UTF8);
        StringBuilder lines = new();
        while (await reader.ReadLineAsync().ConfigureAwait(false) is string line)
        {
            lines.Append(line).Append('\n');
        }

        return lines.ToString();
    }

    private string? FailureToFind(ChildProcessRequest request, out string path)
    {
        path = string.Empty;
        if (SideEffectGate.FindProgramRefusal(request.Program) is string refusal)
        {
            return refusal;
        }

        GoProgramLookup lookup = search.Find(request.Program);
        path = lookup.Path ?? string.Empty;
        return lookup.Failure;
    }

    private static string FailureText(string path, int error) => $"fork/exec {path}: {GoSystemError.Text(error)}";

    private static string? FailureOf(int exitCode) =>
        exitCode == 0 ? null : string.Create(CultureInfo.InvariantCulture, $"exit status {exitCode}");

    private static void SendInput(Stream stream, string input)
    {
        try
        {
            stream.Write(PathBytes.Of(input));
            stream.Close();
        }
        catch (IOException)
        {
            // It ended without reading all of it.
        }
    }
}
