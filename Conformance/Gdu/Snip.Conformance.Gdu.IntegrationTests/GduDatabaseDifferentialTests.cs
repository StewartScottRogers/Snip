using System.Text;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Stores a scan with <c>--db</c> and reads it back with <c>--read-from-storage</c>, each step by <c>snip disk</c> or by the
/// pinned gdu 6.0.0, so that each program also reads the SQLite database the other wrote.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class GduDatabaseDifferentialTests
{
    // Enough files in t/many for b-trees of several levels.
    private const int ManyFiles = 3000;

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
    [DataRow("-npa t/a t/c")]
    [DataRow("-npa --sequential t")]
    public async Task ReadFromStorage_DatabaseOfEitherProgram_IsReadAlikeByBoth(string commandLine)
    {
        string[] arguments = commandLine.Split(' ');
        string gdu = GduOrInconclusive();
        using FixtureTree fixture = WriteFixture();

        string stored = await RunAsync(fixture, SnipExecutablePath, ["disk", "--db", "snip.sqlite", "-npa", "t"]);
        Assert.AreEqual(await RunAsync(fixture, gdu, ["--db", "gdu.sqlite", "-npa", "t"]), stored);

        foreach (string database in new[] { "snip.sqlite", "gdu.sqlite" })
        {
            string expected = await RunAsync(fixture, gdu, ["--db", database, "-r", .. arguments]);
            Assert.AreEqual(expected, await RunAsync(fixture, SnipExecutablePath, ["disk", "--db", database, "-r", .. arguments]), database);
        }
    }

    [TestMethod]
    [DataRow("-np --db t/c/x.yaml t")]
    [DataRow("-np --db t t")]
    [DataRow("-np -r t")]
    [DataRow("-np --db x.sqlite --sequential t")]
    [DataRow("-np --db x.sqlite t/a t/c")]
    public async Task Error_OfTheDatabase_MatchesGdu(string commandLine) => await AssertSameAsync(commandLine);

    [TestMethod]
    [OSCondition(OperatingSystems.Windows | OperatingSystems.Linux)]
    [DataRow("-np --db none.sqlite -r t")]
    [DataRow("-np --db none.badger -r t")]
    [DataRow("-np --db none.sqlite -r t/a t/c")]
    [DataRow("-np --db t/c/x.yaml/sub/x.sqlite t")]
    public async Task Error_OfTheDatabaseWithTheOperatingSystemsText_MatchesGdu(string commandLine) => await AssertSameAsync(commandLine);

    private async Task AssertSameAsync(string commandLine)
    {
        string[] arguments = commandLine.Split(' ');
        string gdu = GduOrInconclusive();
        using FixtureTree fixture = WriteFixture();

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

    private static FixtureTree WriteFixture()
    {
        FixtureTreeBuilder builder = new FixtureTreeBuilder()
            .AddFile("empty.yaml", string.Empty)
            .AddFileOfSize("t/a/one.txt", 1000)
            .AddFileOfSize("t/a/b/two.json", 5000)
            .AddFileOfSize("t/c/x.yaml", 1)
            .AddDirectory("t/e");
        for (int index = 0; index < ManyFiles; index++)
        {
            builder.AddFileOfSize($"t/many/file{index:D4}", index % 7);
        }

        return builder.WriteTo(Path.Combine(Path.GetTempPath(), $"snip-conformance-gdu-db-{Guid.NewGuid():N}"));
    }

    // The exit code, standard output and standard error as one text.
    private async Task<string> RunAsync(FixtureTree fixture, string program, string[] arguments)
    {
        int options = program == SnipExecutablePath ? 1 : 0;
        ProcessCommand command = new(program, [.. arguments[..options], "--config-file", "empty.yaml", .. arguments[options..]], fixture.RootPath);
        ProcessResult result = await new ChildProcessRunner().RunAsync(command, TestContext.CancellationToken);
        return $"{result.ExitCode}\n{Encoding.UTF8.GetString(result.StandardOutput.Span)}\n{Encoding.UTF8.GetString(result.StandardError.Span)}";
    }
}
