using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Snip.Command.Abstractions;
using Snip.SideEffects;

namespace Snip.Fzf;

/// <summary>What opening the finder in a tmux or Zellij popup uses of the machine, besides <see cref="FzfFinderSystem"/>'s seams.</summary>
/// <param name="InputIsOwn">Whether a run reads this process's own standard input, as only the <c>snip</c> executable's does.</param>
/// <param name="ReadEnvironment">Reads every environment variable of this process, which the popup's shell gets again.</param>
/// <param name="OwnCommand">The program and first arguments that start this <c>snip</c> again.</param>
/// <param name="WorkingDirectory">The directory the popup starts in.</param>
/// <param name="CreatePrivateDirectory">Creates an empty temporary directory that only this user can open, and gives its path.</param>
/// <param name="WatchEndSignals">Calls back with the number of a signal that would end this process, which then goes on, until disposed.</param>
internal sealed record FzfPopupMachine(
    Func<SnipInvocation, bool> InputIsOwn,
    Func<IReadOnlyDictionary<string, string>> ReadEnvironment,
    IReadOnlyList<string> OwnCommand,
    string WorkingDirectory,
    Func<string> CreatePrivateDirectory,
    Func<Action<int>, IDisposable> WatchEndSignals)
{
    /// <summary>The real machine this process runs on.</summary>
    /// <returns>The machine.</returns>
    [ExcludeFromCodeCoverage(Justification = "Only names the real process, environment, disk and signals; FzfPopupRunTests replace each.")]
    public static FzfPopupMachine ForThisMachine() => new(
        invocation => FzfTerminalInput.IsOfThisProcess(invocation.Input, Console.In),
        () => Environment.GetEnvironmentVariables().Cast<DictionaryEntry>()
            .ToDictionary(entry => (string)entry.Key, entry => (string?)entry.Value ?? string.Empty, StringComparer.Ordinal),
        CommandStartingThisProgram(Environment.ProcessPath, Environment.GetCommandLineArgs()),
        Environment.CurrentDirectory,
        CreateDirectory,
        Watch);

    [ExcludeFromCodeCoverage(Justification = "Creates a directory in the machine's own temporary folder; FzfPopupRunTests make their own.")]
    private static string CreateDirectory()
    {
        SideEffectGate.ThrowIfFileWriteRefused("snip-fzf-");
        return Directory.CreateTempSubdirectory("snip-fzf-").FullName;
    }

    /// <summary>Gives the command that starts this program again: its executable, or <c>dotnet</c> and the assembly it was started with.</summary>
    /// <param name="processPath">The running executable.</param>
    /// <param name="commandLine">This process's command line, whose first entry names the program or assembly.</param>
    /// <returns>The program and first arguments.</returns>
    internal static IReadOnlyList<string> CommandStartingThisProgram(string? processPath, IReadOnlyList<string> commandLine)
    {
        string program = processPath ?? "snip";
        return Path.GetFileNameWithoutExtension(program) == "dotnet" ? [program, Path.GetFullPath(commandLine[0])] : [program];
    }

    [ExcludeFromCodeCoverage(Justification = "Registers real signal handlers; FzfPopupRunTests raise the signal through the seam.")]
    private static Registrations Watch(Action<int> onSignal)
    {
        // The numbers Linux and macOS give these four, which a shell adds to 128.
        (PosixSignal Signal, int Number)[] ending = [(PosixSignal.SIGHUP, 1), (PosixSignal.SIGINT, 2), (PosixSignal.SIGQUIT, 3), (PosixSignal.SIGTERM, 15)];
        return new Registrations([.. ending.Select(end => PosixSignalRegistration.Create(end.Signal, context =>
        {
            context.Cancel = true;
            onSignal(end.Number);
        }))]);
    }

    [ExcludeFromCodeCoverage(Justification = "Holds real signal handlers.")]
    private sealed class Registrations(PosixSignalRegistration[] signals) : IDisposable
    {
        public void Dispose()
        {
            foreach (PosixSignalRegistration signal in signals)
            {
                signal.Dispose();
            }
        }
    }
}
