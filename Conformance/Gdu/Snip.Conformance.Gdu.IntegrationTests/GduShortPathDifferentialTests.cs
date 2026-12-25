using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Gives <c>snip disk</c> and the pinned gdu 6.0.0 paths with 8.3 short names (ADR-0389), and compares exit code, standard output,
/// standard error and every file left behind. Both run on the same tree at the same path, made again for each, so a short path and
/// the long one are told apart.
/// </summary>
/// <remarks>Ends Inconclusive where the disk of the temporary directory makes no short names.</remarks>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Windows)]
public sealed partial class GduShortPathDifferentialTests
{
    private const int TimeLimitMilliseconds = 120_000;
    private const string WorkName = "work folder";
    private const string InnerName = "inner folder";

    private static readonly string SnipExecutablePath = Path.Combine(AppContext.BaseDirectory, "snip.exe");

    private string _top = string.Empty;

    public TestContext TestContext { get; set; } = null!;

    private string LongWork => Path.Join(_top, WorkName);

    [TestInitialize]
    public void CreateTop() => _top = Directory.CreateTempSubdirectory("snip-conformance-gdu-short-").FullName;

    [TestCleanup]
    public void DeleteTop() => Directory.Delete(_top, recursive: true);

    /// <summary>SHORT and LONG stand for the working directory's two paths, INNER for the short name of a directory in it.</summary>
    [TestMethod]
    [Timeout(TimeLimitMilliseconds, CooperativeCancellation = true)]
    [DataRow("-npa -I .*/target --depth 2 shop")]
    [DataRow(@"-npa -I .*\\target --depth 2 shop")]
    [DataRow(@"-npa -i SHORT\shop\target --depth 2 shop")]
    [DataRow(@"-npa -i LONG\shop\target --depth 2 shop")]
    [DataRow(@"-npa -i shop\target --depth 2 shop")]
    [DataRow(@"-npa -I shop\\target --depth 2 shop")]
    [DataRow("-npa --depth 2")]
    [DataRow(@"-npa --depth 2 SHORT\shop")]
    [DataRow(@"-npa --depth 2 SHORT\shop\")]
    [DataRow(@"-npa --depth 2 LONG\shop")]
    [DataRow(@"-npa --depth 2 -i SHORT\shop\target LONG\shop")]
    [DataRow(@"-npa --depth 2 -i LONG\shop\target SHORT\shop")]
    [DataRow("-npa --depth 2 INNER")]
    [DataRow(@"-npa --depth 2 LONG\INNER\deep")]
    [DataRow(@"-npa --depth 2 INNER\..\shop")]
    [DataRow(@"-npa --depth 2 INNER\nosuch\..\deep")]
    [DataRow(@"-npa -i INNER\deep --depth 2 INNER")]
    [DataRow(@"-npa SHORT\shop LONG\shop")]
    [DataRow(@"-npa SHORT LONG\shop")]
    [DataRow(@"-npa SHORT SHORT\shop")]
    [DataRow(@"-npa INNER\nosuch")]
    [DataRow(@"-npa INNER\deep\file.bin")]
    [DataRow("-npa -t 3 INNER")]
    [DataRow("-npa -X SHORT\\ignored.txt --depth 2 shop")]
    [DataRow("-npa -X ignored-long.txt --depth 2 shop")]
    [DataRow("-npa -G patterns.txt --depth 2 shop")]
    [DataRow("-npa --config-file ignores.yaml --depth 2 shop")]
    [DataRow("-npaL --depth 2 links")]
    [DataRow("-npa --depth 2 links")]
    [DataRow(@"-npa --depth 2 links\toShort")]
    [DataRow("-np -o - shop")]
    [DataRow("-np -o - INNER")]
    [DataRow(@"-np -o INNER\new.json shop")]
    [DataRow(@"-np -o INNER\old.json shop")]
    [DataRow(@"-np -o SHORT\INNER\nosuch\x.json shop")]
    [DataRow(@"-np -o SHORT\INNER shop")]
    [DataRow(@"-np -o LONG\OLDREP shop")]
    [DataRow(@"-np -f INNER\old.json")]
    [DataRow(@"-np -f SHORT\EXPORTED")]
    [DataRow(@"-npa -i SHORT\shop\target -f LONG\EXPORTED")]
    [DataRow(@"-np -f INNER\nosuch.json")]
    [DataRow(@"-np --db INNER\old.json shop")]
    [DataRow(@"-np --db SHORT\INNER\new.sqlite shop")]
    [DataRow(@"-np --db SHORT\STORED INNER")]
    [DataRow(@"-np --db SHORT\OLDREP -o LONG\INNER\..\OLDREP shop")]
    [DataRow(@"-np --db SHORT\stored?database.sqlite -o LONG\STORED shop")]
    [DataRow(@"-np --db LONG\STORED -o SHORT\stored?database.sqlite shop")]
    [DataRow(@"-np --db SHORT\STORED -r shop")]
    [DataRow(@"-np --db SHORT\STORED -r SHORT\shop")]
    [DataRow(@"-np --db SHORT\STORED -r LONG\shop")]
    public async Task ShortPath_FromAShortWorkingDirectory_IsKeptAsByGdu(string arguments) => await AssertMatchesAsync(arguments, isWorkingDirectoryShort: true);

    [TestMethod]
    [Timeout(TimeLimitMilliseconds, CooperativeCancellation = true)]
    [DataRow("-npa -I .*/target --depth 2 shop")]
    [DataRow("-npa --depth 2 shop")]
    [DataRow("-npa --depth 2 INNER")]
    [DataRow(@"-npa --depth 2 SHORT\shop")]
    [DataRow(@"-npa -i SHORT\shop\target --depth 2 shop")]
    [DataRow(@"-npa -i INNER\deep --depth 2 INNER")]
    [DataRow(@"-np -o INNER\new.json INNER")]
    [DataRow(@"-np --db SHORT\STORED -r SHORT\shop")]
    public async Task ShortPath_FromALongWorkingDirectory_IsKeptAsByGdu(string arguments) => await AssertMatchesAsync(arguments, isWorkingDirectoryShort: false);

    private async Task AssertMatchesAsync(string arguments, bool isWorkingDirectoryShort)
    {
        string? gdu = UpstreamEnvironment.Find("gdu", Environment.GetEnvironmentVariable);
        if (gdu is null)
        {
            Assert.Inconclusive($"gdu is not installed: set {UpstreamEnvironment.VariableName("gdu")} with Set-DifferentialEnvironment.ps1.");
        }

        string expected = await RunInANewTreeAsync(gdu, gdu, arguments, isWorkingDirectoryShort);
        string actual = await RunInANewTreeAsync(SnipExecutablePath, gdu, arguments, isWorkingDirectoryShort);
        TestContext.WriteLine(expected);
        Assert.AreEqual(expected, actual);
    }

    private async Task<string> RunInANewTreeAsync(string program, string gdu, string arguments, bool isWorkingDirectoryShort)
    {
        await MakeTreeAsync(gdu);
        try
        {
            string shortWork = ShortPathOf(LongWork);
            string[] words =
            [
                .. arguments.Split(' ').Select(word => word
                    .Replace("?", " ", StringComparison.Ordinal)
                    .Replace("SHORT", shortWork, StringComparison.Ordinal)
                    .Replace("LONG", LongWork, StringComparison.Ordinal)
                    .Replace("INNER", ShortNameOf(InnerName), StringComparison.Ordinal)
                    .Replace("OLDREP", ShortNameOf("old report.json"), StringComparison.Ordinal)
                    .Replace("STORED", ShortNameOf("stored database.sqlite"), StringComparison.Ordinal)
                    .Replace("EXPORTED", ShortNameOf("exported tree.json"), StringComparison.Ordinal)),
            ];
            string answer = await RunAsync(program, words, isWorkingDirectoryShort ? shortWork : LongWork);
            return answer + await DescribeAsync();
        }
        finally
        {
            Directory.Delete(LongWork, recursive: true);
        }
    }

    private async Task MakeTreeAsync(string gdu)
    {
        foreach (string directory in new[] { @"shop\src", @"shop\target", $@"{InnerName}\deep", "links" })
        {
            Directory.CreateDirectory(Path.Join(LongWork, directory));
        }

        string shortWork = ShortPathOf(LongWork);
        if (shortWork == LongWork || !shortWork.Contains('~', StringComparison.Ordinal) || !ShortNameOf(InnerName).Contains('~', StringComparison.Ordinal))
        {
            Assert.Inconclusive("The disk of the temporary directory makes no short names.");
        }

        await WriteAsync(@"shop\src\a.txt", new string('a', 300));
        await WriteAsync(@"shop\target\b.bin", new string('b', 7000));
        await WriteAsync($@"{InnerName}\deep\file.bin", new string('c', 2000));
        await WriteAsync($@"{InnerName}\old.json", new string('x', 9000));
        await WriteAsync("old report.json", new string('y', 9000));
        await WriteAsync("empty.yaml", string.Empty);
        await WriteAsync("ignored.txt", ".*/target\n");
        await WriteAsync("ignored-long.txt", Regex.Escape(Path.Join(LongWork, "shop", "target")) + "\n");
        await WriteAsync("patterns.txt", "target/\n");
        await WriteAsync("ignores.yaml", $"ignore-dirs:\n  - '{Path.Join(shortWork, "shop", "target")}'\n");
        Directory.CreateSymbolicLink(Path.Join(LongWork, "links", "toShort"), Path.Join(shortWork, "shop"));
        File.CreateSymbolicLink(Path.Join(LongWork, "links", "toFile"), Path.Join(shortWork, ShortNameOf(InnerName), "old.json"));
        File.CreateSymbolicLink(Path.Join(LongWork, "links", "broken"), Path.Join(shortWork, "none"));
        await RunAsync(gdu, ["-np", "--db", "stored database.sqlite", Path.Join(shortWork, "shop")], LongWork);
        await RunAsync(gdu, ["-np", "-o", "exported tree.json", Path.Join(shortWork, "shop")], LongWork);
    }

    private Task WriteAsync(string name, string text) => File.WriteAllTextAsync(Path.Join(LongWork, name), text, TestContext.CancellationToken);

    private async Task<string> RunAsync(string program, string[] arguments, string directory)
    {
        string[] command = program == SnipExecutablePath ? ["disk"] : [];
        string[] configuration = arguments.Contains("--config-file") ? [] : ["--config-file", "empty.yaml"];
        ProcessCommand run = new(program, [.. command, .. configuration, .. arguments], directory);
        ProcessResult result = await new ChildProcessRunner().RunAsync(run, TestContext.CancellationToken);
        return Comparable($"{result.ExitCode}\n{Encoding.UTF8.GetString(result.StandardOutput.Span)}\n{Encoding.UTF8.GetString(result.StandardError.Span)}\n");
    }

    private async Task<string> DescribeAsync()
    {
        StringBuilder text = new();
        foreach (string path in Directory.EnumerateFiles(LongWork, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            // A database's bytes are not gdu's (ADR-0205).
            bool isRead = path.EndsWith(".json", StringComparison.Ordinal) && new FileInfo(path).LinkTarget is null;
            text.Append(path).Append(": ").Append(isRead ? await File.ReadAllTextAsync(path, TestContext.CancellationToken) : "not read").Append('\n');
        }

        return Comparable(text.ToString());
    }

    private string ShortNameOf(string name) => Path.GetFileName(ShortPathOf(Path.Join(LongWork, name)));

    private static string ShortPathOf(string path)
    {
        char[] found = new char[short.MaxValue];
        uint length = GetShortPathNameW(path, found, (uint)found.Length);
        return new string(found, 0, (int)length);
    }

    private static string Comparable(string text) => TemporaryNumber().Replace(Time().Replace(text, "$1:0"), ".N.tmp");

    [GeneratedRegex("(\"timestamp\"|\"mtime\"):[0-9]+")]
    private static partial Regex Time();

    [GeneratedRegex(@"\.[0-9]+\.tmp")]
    private static partial Regex TemporaryNumber();

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint GetShortPathNameW(string path, [Out] char[] shortPath, uint length);
}
