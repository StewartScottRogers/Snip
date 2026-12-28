namespace Snip.Conformance.Gdu;

/// <summary>
/// Stores a scan in a BadgerDB directory and reads it back, each step by <c>snip disk</c> or by the pinned gdu 6.0.0, so that
/// each program also reads the database the other wrote. The wide directory's record is over badger's 1 MiB, so it lies in
/// a value log.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class GduBadgerDifferentialTests
{
    private const int WideFiles = 14000;

    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("-npa t")]
    [DataRow("-npaC t")]
    [DataRow("-npsa t")]
    [DataRow("-npa -t 3 t")]
    [DataRow("-npa --depth 3 t")]
    [DataRow("-npa t/a")]
    public async Task ReadFromStorage_DatabaseOfEitherProgram_IsReadAlikeByBoth(string commandLine)
    {
        string[] arguments = commandLine.Split(' ');
        string gdu = GduOrInconclusive();
        using FixtureTree fixture = WriteFixture(wideFiles: 0);

        string stored = await RunAsync(fixture, SnipExecutablePath, ["disk", "--db", "snip.badger", "-npa", "t"]);
        Assert.AreEqual(await RunAsync(fixture, gdu, ["--db", "gdu.badger", "-npa", "t"]), stored);

        foreach (string database in new[] { "snip.badger", "gdu.badger" })
        {
            string expected = await RunAsync(fixture, gdu, ["--db", database, "-r", .. arguments]);
            Assert.AreEqual(expected, await RunAsync(fixture, SnipExecutablePath, ["disk", "--db", database, "-r", .. arguments]), database);
        }
    }

    [TestMethod]
    public async Task ReadFromStorage_RecordsInAValueLog_AreReadAlikeByBoth()
    {
        string gdu = GduOrInconclusive();
        using FixtureTree fixture = WriteFixture(WideFiles);
        await RunAsync(fixture, SnipExecutablePath, ["disk", "--db", "snip.badger", "-npa", "t"]);
        await RunAsync(fixture, gdu, ["--db", "gdu.badger", "-npa", "t"]);

        foreach (string database in new[] { "snip.badger", "gdu.badger" })
        {
            string expected = await RunAsync(fixture, gdu, ["--db", database, "-r", "-npa", "--depth", "2", "t"]);
            Assert.AreEqual(expected, await RunAsync(fixture, SnipExecutablePath, ["disk", "--db", database, "-r", "-npa", "--depth", "2", "t"]), database);
        }
    }

    [TestMethod]
    public async Task Scan_OverTheOtherProgramsDatabase_ReplacesIt()
    {
        string gdu = GduOrInconclusive();
        using FixtureTree fixture = WriteFixture(wideFiles: 0);
        await RunAsync(fixture, gdu, ["--db", "x.badger", "-npa", "t/a"]);

        await RunAsync(fixture, SnipExecutablePath, ["disk", "--db", "x.badger", "-npa", "t"]);
        Assert.AreEqual(await RunAsync(fixture, gdu, ["-npa", "t"]), await RunAsync(fixture, gdu, ["--db", "x.badger", "-r", "-npa", "t"]));
        await RunAsync(fixture, gdu, ["--db", "x.badger", "-npa", "t/a"]);

        Assert.AreEqual(await RunAsync(fixture, gdu, ["-npa", "t/a"]), await RunAsync(fixture, SnipExecutablePath, ["disk", "--db", "x.badger", "-r", "-npa", "t/a"]));
    }

    [TestMethod]
    [DataRow("-np --db foreign t")]
    [DataRow("-np --db file.badger t")]
    [DataRow("-np --db bare.badger t")]
    [DataRow("-np --db magic.badger -r t")]
    [DataRow("-np --db version.badger -r t")]
    [DataRow("-np --db empty.badger -r t")]
    public async Task Error_OfTheDatabase_MatchesGdu(string commandLine)
    {
        string[] arguments = commandLine.Replace("foreign", "foreign.badger", StringComparison.Ordinal).Split(' ');
        string gdu = GduOrInconclusive();
        using FixtureTree fixture = WriteFixture(wideFiles: 0);

        Assert.AreEqual(await RunAsync(fixture, gdu, arguments), await RunAsync(fixture, SnipExecutablePath, ["disk", .. arguments]));
    }

    private static string GduOrInconclusive()
    {
        string? gdu = UpstreamEnvironment.Find("gdu", Environment.GetEnvironmentVariable);
        if (gdu is null)
        {
            Assert.Inconclusive($"gdu is not installed: set {UpstreamEnvironment.VariableName("gdu")} with Set-DifferentialEnvironment.ps1.");
        }

        return gdu;
    }

    private static FixtureTree WriteFixture(int wideFiles)
    {
        FixtureTreeBuilder builder = new FixtureTreeBuilder()
            .AddFile("empty.yaml", string.Empty)
            .AddFileOfSize("t/a/one.txt", 1000)
            .AddFileOfSize("t/a/b/two.json", 5000)
            .AddFileOfSize("t/c/x.yaml", 1)
            .AddDirectory("t/e")
            .AddFile("file.badger", "x")
            .AddFile("foreign.badger/notes.txt", "mine")
            .AddFile("bare.badger/LOCK", string.Empty)
            .AddFile("magic.badger/MANIFEST", "junkjunkjunk")
            .AddFile("version.badger/MANIFEST", "Bdgr\0\0\0\u0009")
            .AddDirectory("empty.badger");
        for (int index = 0; index < wideFiles; index++)
        {
            builder.AddFile($"t/wide/a-rather-long-file-name-to-make-the-record-large-enough-for-the-value-log-{index}.txt", string.Empty);
        }

        return builder.WriteTo(Path.Combine(Path.GetTempPath(), $"snip-conformance-gdu-badger-{Guid.NewGuid():N}"));
    }

    // Exit code, standard output and standard error as one text, so a difference shows what each program said.
    private async Task<string> RunAsync(FixtureTree fixture, string program, string[] arguments)
    {
        int options = program == SnipExecutablePath ? 1 : 0;
        ProcessCommand command = new(program, [.. arguments[..options], "--config-file", "empty.yaml", .. arguments[options..]], fixture.RootPath);
        ProcessResult result = await new ChildProcessRunner().RunAsync(command, TestContext.CancellationToken);
        return $"exit {result.ExitCode}\n{System.Text.Encoding.UTF8.GetString(result.StandardOutput.Span)}\n{System.Text.Encoding.UTF8.GetString(result.StandardError.Span)}";
    }
}
