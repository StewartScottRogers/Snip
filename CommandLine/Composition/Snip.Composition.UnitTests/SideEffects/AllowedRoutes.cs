namespace Snip.Composition.SideEffects;

/// <summary>
/// Every route round <c>SideEffectGate</c> that is let through. Add one only for code that cannot start a program or change a
/// file, such as a native function that only reads; anything else goes through the gate (ADR-0187).
/// </summary>
internal static class AllowedRoutes
{
    private const string AsksTheGateFirst = "Asks the gate before it changes the file's permissions.";
    private const string OnlyDescribesFiles = "Describes a file and changes nothing.";
    private const string OnlyLooksUpAccounts = "Looks up a user or a group.";
    private const string OnlyCalculates = "Mathematics.";
    private const string TerminalAndStreams = "The terminal or a standard stream of this process, not a file.";
    private const string OnlyReadsAFile = "Opens a file to read it.";
    private const string OnlyThisProcess = "Changes this process or its environment and nothing outside it.";
    private const string OpenUntilGated = "BL-508 moves it to the gate. Until then only Snip.Fzf.Finder uses it, through a wrapper that asks the gate.";

    /// <summary>Gets every route that is let through.</summary>
    public static IReadOnlyList<AllowedRoute> All { get; } =
    [
        new(AsksTheGateFirst, "Snip.Csvkit.Sqlite.Writing.DiskSqliteFileStore", "System.IO.File.SetUnixFileMode", "System.IO.FileSystemAclExtensions.SetAccessControl"),
        new(OnlyDescribesFiles, "Snip.Duff.UnixDuffFileStatus", "native.SystemNative_LStat", "native.SystemNative_Stat"),
        new(OnlyLooksUpAccounts, "Snip.Eza.Metadata.Reading.UnixAccountNames", "native.getgrgid", "native.getpwuid"),
        new(OnlyDescribesFiles, "Snip.Eza.Metadata.Reading.UnixFileStatus", "native.SystemNative_LStat", "native.lstat", "native.lstat$INODE64"),
        new(OnlyLooksUpAccounts, "Snip.Fd.Filters.UnixAccountLookup", "native.getgrnam", "native.getpwnam"),
        new(OnlyDescribesFiles, "Snip.Fd.UnixFileOwnerReader", "native.SystemNative_LStat"),
        new(OnlyThisProcess, "Snip.Fzf.Finder.Suspend.PosixJobControl", "native.kill"),
        new(OpenUntilGated, "Snip.Fzf.Process.Running.TerminalStreams", "System.Diagnostics.Process.Start"),
        new(TerminalAndStreams, "Snip.Fzf.Process.Running.TerminalStreams", "System.IO.FileStream..ctor", "native.CreateFileW", "native.GetStdHandle", "native.SetStdHandle"),
        new(OpenUntilGated, "Snip.Fzf.Process.Templates.SystemTemporaryFileStore", "System.IO.File.Delete", "System.IO.FileStream..ctor"),
        new(OnlyDescribesFiles, "Snip.Fzf.Source.Walking.WindowsJunction", "native.FindClose", "native.FindFirstFileW"),
        new(TerminalAndStreams, "Snip.Fzf.Terminal.Platform.Unix.DevTty", "System.IO.FileStream..ctor", "native.select"),
        new(
            TerminalAndStreams,
            "Snip.Fzf.Terminal.Platform.Windows.Kernel32Console",
            "native.CreateFileW", "native.GetConsoleMode", "native.GetConsoleScreenBufferInfo", "native.ReadConsoleInputW", "native.SetConsoleMode",
            "native.WaitForSingleObject", "native.WriteConsoleW"),
        new(OnlyDescribesFiles, "Snip.Gdu.Scanner.Unix.LibcFileStatusReader", "native.__lxstat", "native.lstat", "native.lstat$INODE64"),
        new(
            OnlyCalculates,
            "Snip.Jq.Builtins.Math.Libm.LinuxCMath",
            "native.erf", "native.erfc", "native.exp10", "native.exp2", "native.expm1", "native.hypot", "native.j0", "native.j1", "native.jn",
            "native.lgamma", "native.log1p", "native.tgamma", "native.y0", "native.y1", "native.yn"),
        new(
            OnlyCalculates,
            "Snip.Jq.Builtins.Math.Libm.MacOSCMath",
            "native.__exp10", "native.erf", "native.erfc", "native.exp2", "native.expm1", "native.hypot", "native.j0", "native.j1", "native.jn",
            "native.lgamma", "native.log1p", "native.tgamma", "native.y0", "native.y1", "native.yn"),
        new(
            OnlyCalculates,
            "Snip.Jq.Builtins.Math.Libm.WindowsCMath",
            "native._hypot", "native._j0", "native._j1", "native._jn", "native._y0", "native._y1", "native._yn", "native.erf", "native.erfc",
            "native.exp2", "native.expm1", "native.lgamma", "native.log1p", "native.tgamma"),
        new(OnlyThisProcess, "Snip.Miller.MillerProcessEnvironment", "System.Environment.SetEnvironmentVariable"),
        new(
            OnlyDescribesFiles,
            "Snip.Ripgrep.ProcessFiles",
            "native.GetFileInformationByHandle", "native.GetFileType", "native.GetStdHandle", "native.SystemNative_FStat", "native.SystemNative_Stat"),
        new(OnlyReadsAFile, "Snip.Ripgrep.Searching.FileSearcher", "System.IO.FileStream..ctor"),
        new(TerminalAndStreams, "Snip.StandardStreams.ProcessTerminalWidth", "native.SystemNative_GetWindowSize"),
        new(TerminalAndStreams, "Snip.StandardStreams.UnixStandardDescriptor", "native.poll", "native.read", "native.write"),
        new(OnlyDescribesFiles, "Snip.Walk.UnixFollowedFile", "native.SystemNative_Stat"),
        new(OnlyDescribesFiles, "Snip.Walk.WindowsFollowedFile", "native.CreateFileW", "native.GetFileInformationByHandle"),
    ];
}
