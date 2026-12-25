using System.Text;
using Snip.Conformance.PseudoTerminal;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Presses b and o in the pinned gdu 6.0.0 and in <c>snip disk</c> and compares the arguments, directory and streams of the programs
/// they start, byte for byte, for names a shell or an option parser would read as something else (ADR-0312). The differences
/// that ADR keeps have tests of their own, which say what each program does.
/// </summary>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Linux)]
public sealed class GduLaunchDifferentialTests
{
    private const string AnyTerminal = "/dev/pts/N";
    private const string NullDevice = "/dev/null";
    private const string Typed = "typed $(line) 'here'";

    private static readonly byte[] EnterAlternateScreen = "\u001b[?1049h"u8.ToArray();

    public TestContext TestContext { get; set; } = null!;

    /// <summary>A directory and a file in it both have the name; each program opens both, and starts a shell in the directory.</summary>
    /// <param name="name">The name, a character for each byte. Read as a command, each that can would leave a file "ran".</param>
    [TestMethod]
    [DataRow("with a space")]
    [DataRow("it's \"quoted\"")]
    [DataRow("a;touch ran;$(touch ran)`touch ran`&touch ran|touch ran>ran")]
    [DataRow("$HOME * ? [a] {b,c} ~ # ! \\ %s")]
    [DataRow("line\ntouch ran\nfeed")]
    [DataRow("-h")]
    [DataRow("--help")]
    [DataRow("not\u00FF\u00FEutf-8")]
    public async Task OpenAndShell_OddName_StartsWhatGduStarts(string name)
    {
        await using GduLaunch launch = await GduLaunch.CreateAsync(
            $"""
            printf t > marker.root
            name="$(printf '{OctalOf(name)}')"
            mkdir "./$name"
            head -c 20000 /dev/zero > "./$name/$name"
            printf t > "./$name/marker.inside"
            """,
            TestContext.CancellationToken);
        string before = await launch.ListTreeAsync();
        string[] arguments = ["--shell", launch.ShellPath, launch.TreePath];

        GduLaunchResult gdu = await launch.RunGduAsync(arguments, Script());
        GduLaunchResult snip = await launch.RunSnipAsync(arguments, Script());

        string directory = $"{launch.TreePath}/{name}";
        string[] expected =
        [
            GduLaunchResult.RecordOf([launch.OpenerPath, directory], launch.TreePath, NullDevice),
            GduLaunchResult.RecordOf([launch.OpenerPath, $"{directory}/{name}"], launch.TreePath, NullDevice),
            GduLaunchResult.RecordOf([launch.ShellPath], directory, AnyTerminal, Typed),
            GduLaunchResult.RecordOf([launch.OpenerPath, $"{directory}/{name}"], directory, NullDevice),
        ];
        Assert.AreSequenceEqual(expected, gdu.RecordsOnAnyTerminal(), "gdu");
        Assert.AreSequenceEqual(expected, snip.RecordsOnAnyTerminal(), "snip");
        Assert.AreEqual(0, gdu.Terminal.ExitCode, "gdu's exit code");
        Assert.AreEqual(0, snip.Terminal.ExitCode, "snip's exit code");
        Assert.AreEqual(before, await launch.ListTreeAsync(), "a name ran as a command");

        // The directory is the largest item of the root, so it is selected; in it, the row above the file leads back.
        PtyScript Script() => new PtyScript { ExitTimeout = GduLaunch.Patience }
            .WaitForText("marker.root", GduLaunch.Patience)
            .Type("o")
            .WaitForFile(launch.RecordPath(1), GduLaunch.Patience)
            .Press("enter")
            .WaitForText("marker.inside", GduLaunch.Patience)
            .Press("down").Type("o")
            .WaitForFile(launch.RecordPath(2), GduLaunch.Patience)
            .Type("b")
            .WaitForText(GduLaunch.ShellPrompt, GduLaunch.Patience)
            .Type(Typed).Press("enter")
            .WaitForFile(launch.RecordPath(3), GduLaunch.Patience)
            .WaitForOutput(EnterAlternateScreen, 2, "the UI again", GduLaunch.Patience)
            .WaitForText("marker.inside", GduLaunch.Patience)
            .Type("o")
            .WaitForFile(launch.RecordPath(4), GduLaunch.Patience)
            .Type("q");
    }

    [TestMethod]
    public async Task Shell_NoOption_StartsTheOneShellNames()
    {
        await using GduLaunch launch = await GduLaunch.CreateAsync("printf t > marker.root", TestContext.CancellationToken);
        PtyScript script = new PtyScript { ExitTimeout = GduLaunch.Patience }
            .WaitForText("marker.root", GduLaunch.Patience)
            .Type("b")
            .WaitForText(GduLaunch.ShellPrompt, GduLaunch.Patience)
            .Type(Typed).Press("enter")
            .WaitForOutput(EnterAlternateScreen, 2, "the UI again", GduLaunch.Patience)
            .WaitForText("marker.root", GduLaunch.Patience)
            .Type("q");

        GduLaunchResult gdu = await launch.RunGduAsync([launch.TreePath], script);
        GduLaunchResult snip = await launch.RunSnipAsync([launch.TreePath], script);

        string[] expected = [GduLaunchResult.RecordOf([launch.ShellPath], launch.TreePath, AnyTerminal, Typed)];
        Assert.AreSequenceEqual(expected, gdu.RecordsOnAnyTerminal(), "gdu");
        Assert.AreSequenceEqual(expected, snip.RecordsOnAnyTerminal(), "snip");
    }

    /// <summary>ADR-0312: gdu starts a program out of the directory it lists; snip does not.</summary>
    [TestMethod]
    public async Task Shell_RelativePath_OnlyGduStartsIt()
    {
        await using GduLaunch launch = await GduLaunch.CreateAsync("printf t > marker.root", TestContext.CancellationToken);
        File.Copy(launch.OpenerPath, Path.Combine(launch.TreePath, "evil"));
        string[] arguments = ["--shell", "./evil", launch.TreePath];

        GduLaunchResult gdu = await launch.RunGduAsync(arguments, Shown().Type("b").WaitForFile(launch.RecordPath(1), GduLaunch.Patience)
            .WaitForOutput(EnterAlternateScreen, 2, "the UI again", GduLaunch.Patience).WaitForText("marker.root", GduLaunch.Patience).Type("q"));
        GduLaunchResult snip = await launch.RunSnipAsync(arguments, Shown().Type("b")
            .WaitForText("Error executing shell: exec: \"./evil\": cannot run executable", GduLaunch.Patience).Press("enter").Type("q"));

        Assert.AreSequenceEqual([GduLaunchResult.RecordOf(["./evil"], launch.TreePath, AnyTerminal)], gdu.RecordsOnAnyTerminal());
        Assert.IsEmpty(snip.Records);
    }

    /// <summary>ADR-0312: an export can name a path that is an option; gdu gives it to the opener, snip does not.</summary>
    [TestMethod]
    public async Task Open_ExportWhosePathIsAnOption_OnlyGduOpensIt()
    {
        await using GduLaunch launch = await GduLaunch.CreateAsync("printf '[1,2,{\"progname\":\"gdu\"},[{\"name\":\"-h\"},{\"name\":\"f\",\"asize\":2000}]]' > export.json", TestContext.CancellationToken);
        string[] arguments = ["-f", Path.Combine(launch.TreePath, "export.json")];
        PtyScript listed = new PtyScript { ExitTimeout = GduLaunch.Patience }.WaitForText("-h ---", GduLaunch.Patience).Type("o");
        PtyScript listedAgain = new PtyScript { ExitTimeout = GduLaunch.Patience }.WaitForText("-h ---", GduLaunch.Patience).Type("o");

        GduLaunchResult gdu = await launch.RunGduAsync(arguments, listed.WaitForFile(launch.RecordPath(1), GduLaunch.Patience).Type("q"));
        GduLaunchResult snip = await launch.RunSnipAsync(arguments, listedAgain.WaitForText("Error opening: -h/f: not an absolute path", GduLaunch.Patience).Press("enter").Type("q"));

        Assert.AreSequenceEqual([GduLaunchResult.RecordOf([launch.OpenerPath, "-h/f"], launch.TreePath, NullDevice)], gdu.Records);
        Assert.IsEmpty(snip.Records);
    }

    /// <summary>ADR-0312: .NET does not tell a signal from an exit code.</summary>
    [TestMethod]
    public async Task Shell_EndedByASignal_IsReportedInOtherWords()
    {
        await using GduLaunch launch = await GduLaunch.CreateAsync("printf t > marker.root", TestContext.CancellationToken);
        string[] arguments = ["--shell", launch.KilledShellPath, launch.TreePath];

        GduLaunchResult gdu = await launch.RunGduAsync(arguments, Shown().Type("b").WaitForText("Error executing shell: signal: killed", GduLaunch.Patience).Press("enter").Type("q"));
        GduLaunchResult snip = await launch.RunSnipAsync(arguments, Shown().Type("b").WaitForText("Error executing shell: exit status 137", GduLaunch.Patience).Press("enter").Type("q"));

        Assert.AreEqual(0, gdu.Terminal.ExitCode);
        Assert.AreEqual(0, snip.Terminal.ExitCode);
    }

    private static PtyScript Shown() => new PtyScript { ExitTimeout = GduLaunch.Patience }.WaitForText("marker.root", GduLaunch.Patience);

    private static string OctalOf(string name) =>
        string.Concat(Encoding.Latin1.GetBytes(name).Select(value => "\\" + Convert.ToString(value, 8).PadLeft(3, '0')));
}
