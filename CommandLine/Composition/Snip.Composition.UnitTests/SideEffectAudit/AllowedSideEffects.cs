namespace Snip.Composition.SideEffectAudit;

/// <summary>A side effect that may stay without a question to <c>SideEffectGate</c>.</summary>
/// <param name="Method">The method that makes the call, as <see cref="UngatedSideEffect.Method"/> names it.</param>
/// <param name="Call">What it calls, as <see cref="UngatedSideEffect.Call"/> names it.</param>
/// <param name="Reason">Why an MCP call cannot change anything through it, or the task that will close it.</param>
internal sealed record AllowedSideEffect(string Method, string Call, string Reason);

/// <summary>The list of them. An entry that matches nothing any more fails the test, so that it cannot allow a later call.</summary>
internal static class AllowedSideEffects
{
    public static IReadOnlyList<AllowedSideEffect> All { get; } =
    [
        // snip view asks the terminal for its colours. SystemTerminalDevice.Open, which asks the gate, comes first and throws.
        new("Snip.Bat.ColourSchemes.UnixTerminalInput.Open", "System.IO.File.OpenHandle", AfterBatOpenedTheTerminal),
        new("Snip.Bat.ColourSchemes.UnixTerminalInput.Request", "ioctl (P/Invoke)", AfterBatOpenedTheTerminal),
        new("Snip.Bat.ColourSchemes.WindowsConsoleInput.Type", "CreateFileW (P/Invoke)", AfterBatOpenedTheTerminal),
        new("Snip.Bat.ColourSchemes.WindowsConsoleInput.Type", "GenerateConsoleCtrlEvent (P/Invoke)", AfterBatOpenedTheTerminal),
        new("Snip.Bat.ColourSchemes.WindowsConsoleInput.Type", "WriteConsoleInputW (P/Invoke)", AfterBatOpenedTheTerminal),

        new("Snip.Csvkit.Sqlite.Writing.DiskSqliteFileStore.OpenExisting", "new System.IO.FileStream",
            "OpenToReplace opens a database to write, and the MCP server's snip csv has ReadOnlySqliteFileStore in its place, which refuses that (ADR-0183)."),
        new("Snip.Csvkit.Sqlite.Writing.DiskSqliteFileStore.CopyUnixMode", "System.IO.File.SetUnixFileMode", OnlyFromCopyAccess),
        new("Snip.Csvkit.Sqlite.Writing.DiskSqliteFileStore.CopyWindowsAccessList", "System.IO.FileSystemAclExtensions.SetAccessControl", OnlyFromCopyAccess),

        new("Snip.Fzf.Finder.Suspend.PosixJobControl.Stop", "kill (P/Invoke)",
            "Stops snip itself for the shell, from a finder that has opened the terminal, which the gate refuses (SystemTerminalDevice.Open)."),
        new("Snip.Fzf.Process.Templates.SystemTemporaryFileStore.Delete", "System.IO.File.Delete",
            "FzfExpandedCommand.Dispose gives it only the files that Create wrote, and Create asks the gate."),

        new("Snip.Gdu.Scanner.ExclusiveUsage.SystemSharedUsageMeter.LinuxCalls.Open", "open (P/Invoke)",
            "Opens to read: its flags are O_NONBLOCK, O_CLOEXEC and O_NOFOLLOW, whose number depends on the processor and so is no constant."),
        new("Snip.Gdu.Scanner.ExclusiveUsage.SystemSharedUsageMeter.LinuxCalls.ReadExtents", "ioctl (P/Invoke)", "FS_IOC_FIEMAP reads where a file's data lies."),
        new("Snip.Gdu.Tui.Actions.Launching.PosixJobControl.Stop", "kill (P/Invoke)", "Stops snip itself for the shell. " + InGduTerminalUI),
        new("Snip.Gdu.Tui.Processes.WorkingDirectory.MoveTo", "SetCurrentDirectoryW (P/Invoke)", InGduTerminalUI),
        new("Snip.Gdu.Tui.Processes.WorkingDirectory.MoveTo", "SystemNative_ChDir (P/Invoke)", InGduTerminalUI),

        new("Snip.ProgramStart.ChildExitSignal.StopIgnoring", "signal (P/Invoke)",
            "Changes a setting of snip's own process only. Main of snip and snip-mcp calls it before anything else, and no command does (ADR-0417)."),

        new("Snip.StandardStreams.UnixStandardDescriptor.Write", "write (P/Invoke)", ToAnOpenStandardStream),
        new("Snip.StandardStreams.WindowsStandardDescriptor.FindOutput", "WriteFile (P/Invoke)", ToAnOpenStandardStream),
        new("Snip.StandardStreams.WindowsStandardDescriptor.Write", "WriteFile (P/Invoke)", ToAnOpenStandardStream),
    ];

    private const string AfterBatOpenedTheTerminal =
        "TerminalColourSchemeDetector comes here only after SystemTerminalDevice.Open, which asks the gate: it counts keys on the open device and types back only what it read there.";

    private const string OnlyFromCopyAccess = "Runs only as CopyAccessHere, which CopyAccess calls after it asked the gate; the delegate is made earlier.";

    private const string InGduTerminalUI = "Only gdu's terminal UI does it, after GduTui.Run opened the terminal, which the gate refuses (SystemTerminalDevice.Open).";

    private const string ToAnOpenStandardStream = "Writes to the standard stream the process was started with and opens nothing.";
}
