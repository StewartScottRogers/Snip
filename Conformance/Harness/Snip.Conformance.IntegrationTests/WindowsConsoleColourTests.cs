using System.Diagnostics;
using System.Runtime.Versioning;

namespace Snip.Conformance;

/// <summary>
/// Runs <c>snip</c> in a console of its own, without a window, whose output mode is 3: there escape sequences are shown as text, as in a
/// console window that has just been opened. Mode 7, in which they act, is what each upstream leaves behind (ADR-0450).
/// </summary>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Windows)]
[SupportedOSPlatform("windows")]
public sealed class WindowsConsoleColourTests
{
    // Each line of cases.txt is NO_COLOR's value, or nothing to leave it unset, then whether standard output is a pipe, then the arguments.
    // Each line written is the console's mode afterwards, whether an escape character is on its screen, and whether anything is.
    private const string Script = """
        param([string] $Snip, [string] $Folder)
        $ErrorActionPreference = 'Stop'
        Add-Type -Namespace Native -Name Console -MemberDefinition @'
        [DllImport("kernel32", CharSet = CharSet.Unicode)] public static extern IntPtr CreateFileW(string name, uint access, uint share, IntPtr security, uint disposition, uint flags, IntPtr template);
        [DllImport("kernel32")] public static extern bool GetConsoleMode(IntPtr console, out uint mode);
        [DllImport("kernel32")] public static extern bool SetConsoleMode(IntPtr console, uint mode);
        [DllImport("kernel32", CharSet = CharSet.Unicode)] public static extern bool ReadConsoleOutputCharacterW(IntPtr console, [Out] char[] text, uint length, uint position, out uint read);
        '@
        $console = [Native.Console]::CreateFileW('CONOUT$', [uint32] 3221225472, 3, [IntPtr]::Zero, 3, 0, [IntPtr]::Zero)
        $lines = foreach ($case in [IO.File]::ReadAllLines("$Folder\cases.txt")) {
            $noColour, $piped, $arguments = $case.Split('|')
            [Console]::Clear()
            $start = New-Object Diagnostics.ProcessStartInfo $Snip, $arguments
            $start.UseShellExecute = $false
            $start.WorkingDirectory = $Folder
            $start.RedirectStandardOutput = $piped -eq 'True'
            $start.EnvironmentVariables.Remove('NO_COLOR')
            if ($noColour) { $start.EnvironmentVariables['NO_COLOR'] = $noColour }
            [void] [Native.Console]::SetConsoleMode($console, 3)
            $process = [Diagnostics.Process]::Start($start)
            if ($start.RedirectStandardOutput) { [void] $process.StandardOutput.ReadToEnd() }
            $process.WaitForExit()
            $mode = [uint32] 0
            [void] [Native.Console]::GetConsoleMode($console, [ref] $mode)
            $text = New-Object char[] 4000
            $read = [uint32] 0
            [void] [Native.Console]::ReadConsoleOutputCharacterW($console, $text, $text.Length, 0, [ref] $read)
            $shown = -join $text
            "$mode $($shown.Contains([string] [char] 27) -or $shown.Contains([string] [char] 0x2190)) $($shown.Trim().Length -gt 0)"
        }
        [IO.File]::WriteAllLines("$Folder\modes.txt", [string[]] $lines)
        """;

    private const string Acts = "7 False True";
    private const string LeftAlone = "3 False True";
    private const string LeftAloneAndEmpty = "3 False False";
    private const string ShownAsText = "3 True True";

    private static readonly (string Expected, string NoColour, bool Piped, string Arguments)[] Cases =
    [
        (Acts, "", false, "find ."),
        (Acts, "", false, "search hello a.txt"),
        (Acts, "", false, "list -l ."),
        (Acts, "", false, "view -pp a.json"),
        (Acts, "", false, "view -pp nosuchfile"),
        (Acts, "", false, "json -C . a.json"),
        (Acts, "", false, "data --ojson --icsv cat a.csv"),
        (Acts, "", false, "disk -n -p ."),
        (LeftAlone, "1", false, "find ."),
        (LeftAlone, "1", false, "search hello a.txt"),
        (LeftAlone, "1", false, "list -l ."),
        (LeftAlone, "1", false, "view -pp a.json"),
        (LeftAlone, "1", false, "json . a.json"),
        (LeftAlone, "1", false, "data --ojson --icsv cat a.csv"),
        (LeftAlone, "1", false, "disk -n -p ."),
        (LeftAlone, "", false, "find --color never ."),
        (LeftAlone, "", false, "search --color never hello a.txt"),
        (LeftAlone, "", false, "list -l --color never ."),
        (LeftAlone, "", false, "view -pp --color never a.json"),
        (LeftAlone, "", false, "json -M . a.json"),
        (LeftAlone, "", false, "data -M --ojson --icsv cat a.csv"),
        (LeftAlone, "", false, "disk -n -p -c ."),
        (LeftAloneAndEmpty, "", true, "find --color always ."),
        (LeftAloneAndEmpty, "", true, "search --color always hello a.txt"),
        (LeftAloneAndEmpty, "", true, "list -l --color always ."),
        (LeftAloneAndEmpty, "", true, "view -pp --color always a.json"),
        (LeftAloneAndEmpty, "", true, "json -C . a.json"),
        (LeftAloneAndEmpty, "", true, "data -C --ojson --icsv cat a.csv"),

        // As eza does with a hyperlink and no colour, and as it is with a command whose upstream never touches the mode.
        (ShownAsText, "", false, "list --color never --hyperlink always a.txt"),
        (ShownAsText, "", false, "csv csvcut escape.csv"),
    ];

    public required TestContext TestContext { get; set; }

    [TestMethod]
    [Timeout(300_000, CooperativeCancellation = true)]
    public async Task Snip_ConsoleThatShowsEscapesAsText_ActsOnThemOnlyWhenColoursAreWrittenToIt()
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("snip-console-");
        try
        {
            Write(folder, "a.txt", "hello\n");
            Write(folder, "a.json", "{\"a\":1}\n");
            Write(folder, "a.csv", "a,b\n1,2\n");
            Write(folder, "escape.csv", "a,b\n\u001b[31mred,2\n");
            Write(folder, "run.ps1", Script);
            Write(folder, "cases.txt", string.Concat(Cases.Select(run => $"{run.NoColour}|{run.Piped}|{run.Arguments}\n")));

            await RunScriptInAConsoleWithoutAWindowAsync(folder);

            string[] modes = await File.ReadAllLinesAsync(Path.Combine(folder.FullName, "modes.txt"), TestContext.CancellationToken);
            string expected = string.Join('\n', Cases.Select(run => $"{Describe(run)}: {run.Expected}"));
            string actual = string.Join('\n', Cases.Zip(modes, (run, mode) => $"{Describe(run)}: {mode}"));
            Assert.AreEqual(expected, actual);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    private static string Describe((string Expected, string NoColour, bool Piped, string Arguments) run) =>
        $"{(run.NoColour.Length > 0 ? "NO_COLOR " : string.Empty)}{run.Arguments}{(run.Piped ? " | cat" : string.Empty)}";

    private static void Write(DirectoryInfo folder, string name, string content) => File.WriteAllText(Path.Combine(folder.FullName, name), content);

    private async Task RunScriptInAConsoleWithoutAWindowAsync(DirectoryInfo folder)
    {
        string snip = Path.Combine(AppContext.BaseDirectory, "snip.exe");
        ProcessStartInfo start = new("powershell.exe", ["-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(folder.FullName, "run.ps1"), snip, folder.FullName])
        {
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (string variable in new[] { "TERM", "COLORTERM", "LS_COLORS", "BAT_PAGER", "BAT_THEME", "MLR_NO_COLOR", "MLR_ALWAYS_COLOR", "MSYSTEM" })
        {
            start.Environment.Remove(variable);
        }

        using Process process = Process.Start(start)!;
        try
        {
            await process.WaitForExitAsync(TestContext.CancellationToken);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }

        Assert.AreEqual(0, process.ExitCode);
    }
}
