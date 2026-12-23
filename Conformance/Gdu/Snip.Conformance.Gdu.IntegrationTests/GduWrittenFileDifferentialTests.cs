using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Runs <c>snip disk --write-config</c> and <c>--log-file</c> and the pinned gdu 6.0.0 on the same tree, and compares exit
/// code, standard output, standard error and the files written: the config file byte for byte, the log's times and memory
/// addresses aside. Every case names its config file or a home directory of its own, so the developer's is never touched.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed partial class GduWrittenFileDifferentialTests
{
    private const string UserFile =
        "# my comment\nno-color: true # why\nbogus: 3\nstyle:\n  footer:\n    text-color: red\n    background-color: \"#2479D0\"\n  odd: 1\n"
        + "log-file:\nweb:\n  open-browser: true\nignore-dirs:\nmin-size: ~\ntype: [a, ~, \"\"]\ncleanup:\n  exclude: [a, ~, \"b c\"]\n  rules:\n    - ~\n    - category: cache\n"
        + "      dir: x*\n      markers: [p, q]\n    - path: ~/t\n      foo: 1\n";

    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("--config-file new.yaml t")]
    [DataRow("--config-file user.yaml t")]
    [DataRow("--config-file broken.yaml -a t")]
    [DataRow("--config-file repeated.yaml t")]
    [DataRow("--config-file new.yaml --config-file user.yaml t")]
    [DataRow("--config-file empty.yaml -i /a,/b -m 3 --top 2 --min-size 1 --max-age 7d --web-listen x -l /dev/null t")]
    [DataRow("--config-file t t")]
    [DataRow("--config-file empty.yaml -v")]
    [DataRow("--config-file empty.yaml -h")]
    [DataRow("--config-file= t")]
    [DataRow("t")]
    public async Task WriteConfig_File_IsWhatGduWrites(string commandLine)
    {
        await AssertMatchesAsync(["-np", "--write-config", .. commandLine.Split(' ')]);
    }

    [TestMethod]
    [DataRow("yes|1|1.5|2001-01-01|a:b|-|null|~|12:30:45|+1:2.5|1:60|1:60:1|1_:2|\u00e9|#x|'q'|a: b|x #y|trail:")]
    [DataRow(" lead|tab\tx|*a|@b|%c|0x1f|0b1|1_000|.inf|true|=|-x|- x|?|? x|---a|...b|..b|[z|{z|a>|>b|!d|&e|`f|trail ")]
    [DataRow("1e3|+1|0o7|010|.5|.|NaN|.nan|?x|:x|: |:|x#|x: |+|_1|1:2.a|1:2._|\U0001F600|\u007f|\u0085|\u00a0|\u200b|\\")]
    public async Task WriteConfig_TextThatYamlMayMisread_IsQuotedAsGduDoes(string texts)
    {
        await AssertMatchesAsync(["-np", "--write-config", "--config-file", "new.yaml", .. texts.Split('|').SelectMany(text => new[] { "-T", text }), "t"]);
    }

    [TestMethod]
    [DataRow("t")]
    [DataRow("t/a t/c")]
    [DataRow("-m 2 -T txt t")]
    [DataRow("-H -E yaml -I .*c t")]
    [DataRow("--max-age 100y -k --output-attrs name,asize t")]
    [DataRow("-i , -s t")]
    [DataRow("-o - -s nosuch")]
    [DataRow("t t/a")]
    [DataRow("-f nosuch t")]
    [DataRow("-m 1 -v")]
    [DataRow("-h")]
    [DataRow("--bogus")]
    public async Task LogFile_File_HoldsGdusLines(string commandLine)
    {
        await AssertMatchesAsync(["-np", "-l", "old.log", "--config-file", "user.yaml", .. commandLine.Split(' ')]);
    }

    [TestMethod]
    [DataRow("-l t t")]
    [DataRow("-l no/x.log t")]
    [DataRow("--write-config -l same.yaml --config-file same.yaml t")]
    [DataRow("--config-file log.yaml t")]
    public async Task LogFile_UnusualTarget_AnswersAsGdu(string commandLine)
    {
        await AssertMatchesAsync(["-np", "--config-file", "empty.yaml", .. commandLine.Split(' ')]);
    }

    private static FixtureTreeBuilder NewFixture() => new FixtureTreeBuilder()
        .AddFile("empty.yaml", string.Empty)
        .AddFile("user.yaml", UserFile)
        .AddFile("broken.yaml", "no-color: [\n")
        .AddFile("repeated.yaml", "top: x\ntop: 2\ntop: 3\nno-color: 3\n")
        .AddFile("log.yaml", "log-file: from.log\n")
        .AddFile("old.log", new string('x', 9000))
        .AddDirectory("home")
        .AddFileOfSize("t/a/one.txt", 1000)
        .AddFileOfSize("t/a/b/two.json", 5000)
        .AddFileOfSize("t/c/x.yaml", 1)
        .AddFileOfSize("t/.h/h.txt", 300);

    private async Task AssertMatchesAsync(string[] arguments)
    {
        string? gdu = UpstreamEnvironment.Find("gdu", Environment.GetEnvironmentVariable);
        if (gdu is null)
        {
            Assert.Inconclusive($"gdu is not installed: set {UpstreamEnvironment.VariableName("gdu")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-gdu-");
        try
        {
            string root = Path.Join(temporary.FullName, "fixture");
            Assert.AreEqual(await RunAsync(gdu, root, arguments), await RunAsync(SnipExecutablePath, root, ["disk", .. arguments]));
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    // Both run in a tree at the same path, as the lines hold absolute paths.
    private async Task<string> RunAsync(string executablePath, string root, string[] arguments)
    {
        using FixtureTree tree = NewFixture().WriteTo(root);
        string home = Path.Join(tree.RootPath, "home");
        ProcessCommand command = new(executablePath, arguments, tree.RootPath)
        {
            Environment = new Dictionary<string, string?> { ["HOME"] = home, ["USERPROFILE"] = home },
        };
        ProcessResult result = await new ChildProcessRunner().RunAsync(command, TestContext.CancellationToken);
        StringBuilder text = new($"exit {result.ExitCode}\n{Encoding.UTF8.GetString(result.StandardOutput.Span)}\n{Encoding.UTF8.GetString(result.StandardError.Span)}\n");
        foreach (string path in Directory.EnumerateFiles(tree.RootPath, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            string content = await File.ReadAllTextAsync(path, TestContext.CancellationToken);
            text.Append(path).Append(":\n").Append(content.StartsWith("time=", StringComparison.Ordinal) ? Comparable(content) : content);
        }

        return text.ToString();
    }

    // Directories are scanned at the same time, so what the scan logs has no fixed order: the lines are sorted.
    private static string Comparable(string log) =>
        string.Join('\n', Address().Replace(Time().Replace(log, "time=T"), "$1:(set)").Split('\n').Order(StringComparer.Ordinal));

    [GeneratedRegex(@"^time=\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d\.\d{3}(Z|[+-]\d\d:\d\d)", RegexOptions.Multiline)]
    private static partial Regex Time();

    [GeneratedRegex("(IgnoreDirPattern|TimeFilter):0x[0-9a-f]+")]
    private static partial Regex Address();
}
