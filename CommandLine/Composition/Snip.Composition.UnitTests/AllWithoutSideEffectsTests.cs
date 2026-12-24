using System.Text;
using Snip.Command.Abstractions;
using Snip.Csvkit.In2csv.UnitTests.Excel;

namespace Snip.Composition;

/// <summary>
/// Runs the real commands of <see cref="CommandCatalogue.AllWithoutSideEffects"/> over a temporary directory, one case per
/// way a command could write a file or run a program (ADR-0213). Every command line would leave a new or changed file if it
/// were not refused, so the directory's contents show that nothing was written and nothing ran.
/// </summary>
[TestClass]
public sealed class AllWithoutSideEffectsTests
{
    // DIR is the temporary directory, SHELL and FLAG the platform's shell and its option for a command line. A program
    // that ran would create DIR/new.txt.
    private const string Touch = "echo ran > new.txt";

    public required TestContext TestContext { get; set; }

    [TestMethod]
    [DataRow("find", new[] { "data", "DIR", "-x", "SHELL", "FLAG", Touch }, "running", DisplayName = "fd -x")]
    [DataRow("find", new[] { "data", "DIR", "-X", "SHELL", "FLAG", Touch }, "running", DisplayName = "fd -X")]
    [DataRow("search", new[] { "--pre", "SHELL", "x", "DIR/data.csv" }, "running", DisplayName = "rg --pre")]
    [DataRow("search", new[] { "--pre", "SHELL", "--pre-glob", "#n", "x", "DIR/data.csv" }, "running", DisplayName = "rg --pre with a --pre-glob comment")]
    [DataRow("fuzzy", new[] { "-1", "--bind", "start:reload:" + Touch }, "running", DisplayName = "fzf start:reload")]
    [DataRow("fuzzy", new[] { "-f", "a", "--bind", "start:reload:" + Touch }, "running", DisplayName = "fzf -f start:reload")]
    [DataRow("fuzzy", new[] { "-f", "a", "--with-shell", "SHELL FLAG", "--bind", "start:reload-sync:" + Touch }, "running", DisplayName = "fzf -f start:reload-sync --with-shell")]
    [DataRow("fuzzy", new[] { "-1", "-q", "a", "--history", "DIR/new.txt" }, "writing", DisplayName = "fzf --history")]
    [DataRow("disk", new[] { "-n", "-o", "DIR/new.txt", "DIR" }, "writing", DisplayName = "gdu -o a new file")]
    [DataRow("disk", new[] { "-n", "-o", "DIR/data.csv", "DIR" }, "writing", DisplayName = "gdu -o an existing file")]
    [DataRow("disk", new[] { "-n", "--db", "DIR/new.db", "DIR" }, "writing", DisplayName = "gdu --db a new file")]
    [DataRow("disk", new[] { "-n", "--db", "DIR/sub/new.db", "DIR" }, "writing", DisplayName = "gdu --db in a new directory")]
    [DataRow("disk", new[] { "-n", "-r", "--db", "DIR/empty.db", "DIR" }, "writing", DisplayName = "gdu -r on an empty file")]
    [DataRow("disk", new[] { "-n", "-l", "DIR/new.txt", "DIR" }, "writing", DisplayName = "gdu -l a new file")]
    [DataRow("disk", new[] { "-n", "--log-file=DIR/data.csv", "DIR" }, "writing", DisplayName = "gdu -l an existing file")]
    [DataRow("disk", new[] { "-n", "--config-file", "DIR/log.yaml", "DIR" }, "writing", DisplayName = "gdu with a log file named in the config file")]
    [DataRow("disk", new[] { "-n", "--write-config", "--config-file", "DIR/new.yaml", "DIR" }, "writing", DisplayName = "gdu --write-config a new file")]
    [DataRow("disk", new[] { "-n", "--write-config", "--config-file", "DIR/log.yaml", "DIR" }, "writing", DisplayName = "gdu --write-config an existing file")]
    [DataRow("disk", new[] { "--interactive", "DIR" }, "opening the terminal", DisplayName = "gdu --interactive")]
    [DataRow("view", new[] { "--paging=always", "--pager=sort", "DIR/data.csv" }, "running", DisplayName = "bat --pager")]
    [DataRow("view", new[] { "cache", "--clear", "--target", "DIR" }, "writing", DisplayName = "bat cache --clear")]
    [DataRow("view", new[] { "cache", "--build", "--source", "DIR", "--target", "DIR" }, "writing", DisplayName = "bat cache --build")]
    [DataRow("csv", new[] { "in2csv", "--write-sheets", "-", "DIR/book.xlsx" }, "writing", DisplayName = "in2csv --write-sheets")]
    [DataRow("data", new[] { "--icsv", "--ojson", "put", "-q", "tee > \"DIR/new.txt\", $*", "DIR/data.csv" }, "writing", DisplayName = "mlr put tee >")]
    [DataRow("data", new[] { "--icsv", "--ojson", "put", "-q", "print > \"DIR/data.csv\", $a", "DIR/data.csv" }, "writing", DisplayName = "mlr put print > its own input")]
    [DataRow("data", new[] { "--icsv", "--ojson", "put", "-q", "emit >> \"DIR/data.csv\", $*", "DIR/data.csv" }, "writing", DisplayName = "mlr put emit >>")]
    [DataRow("data", new[] { "--icsv", "--ojson", "put", "-q", "print | \"" + Touch + "\", $a", "DIR/data.csv" }, "running", DisplayName = "mlr put print |")]
    [DataRow("data", new[] { "--icsv", "--ojson", "tee", "DIR/new.txt", "DIR/data.csv" }, "writing", DisplayName = "mlr tee")]
    [DataRow("data", new[] { "--icsv", "--ojson", "tee", "-a", "DIR/data.csv", "DIR/data.csv" }, "writing", DisplayName = "mlr tee -a its own input")]
    [DataRow("data", new[] { "--icsv", "--ojson", "tee", "-p", Touch, "DIR/data.csv" }, "running", DisplayName = "mlr tee -p")]
    [DataRow("data", new[] { "--icsv", "--ojson", "split", "-n", "1", "--prefix", "DIR/new", "DIR/data.csv" }, "writing", DisplayName = "mlr split")]
    [DataRow("data", new[] { "--icsv", "--ojson", "split", "-g", "a", "--folder", "DIR/new", "DIR/data.csv" }, "writing", DisplayName = "mlr split --folder")]
    [DataRow("data", new[] { "--icsv", "--ojson", "put", "$b = system(\"" + Touch + "\")", "DIR/data.csv" }, "running", DisplayName = "mlr system")]
    [DataRow("data", new[] { "--icsv", "--ojson", "put", "$b = exec(\"SHELL\", [\"FLAG\", \"" + Touch + "\"])", "DIR/data.csv" }, "running", DisplayName = "mlr exec")]
    public void Run_CommandLineWithASideEffect_IsRefusedAndNothingIsWrittenOrRun(string name, string[] arguments, string sideEffect)
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-refused-");
        try
        {
            Fill(directory);
            string[] before = Contents(directory);

            (int exitCode, string error) = Run(name, arguments, directory);

            CollectionAssert.AreEqual(before, Contents(directory), error);
            Assert.IsFalse(File.Exists("new.txt"), "A program ran in the working directory.");
            StringAssert.Contains(error, $"snip {name}: {sideEffect}");
            StringAssert.EndsWith(error, " is not allowed here; the snip command line allows it\n");
            Assert.AreEqual(2, exitCode, error);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [TestMethod]
    [DataRow("find", new[] { "nothing-matches", "DIR", "-x", "SHELL" }, 0, DisplayName = "fd -x with no match")]
    [DataRow("search", new[] { "x", "DIR/data.csv" }, 0, DisplayName = "rg")]
    [DataRow("fuzzy", new[] { "-f", "a" }, 0, DisplayName = "fzf -f")]
    [DataRow("disk", new[] { "-n", "-o", "-", "DIR" }, 0, DisplayName = "gdu -o -")]
    [DataRow("disk", new[] { "-n", "-l", "-", "DIR" }, 0, DisplayName = "gdu -l -")]
    [DataRow("view", new[] { "DIR/data.csv" }, 0, DisplayName = "bat")]
    [DataRow("view", new[] { "--pager=sort", "--help" }, 0, DisplayName = "bat --help, which bat pages")]
    [DataRow("view", new[] { "cache" }, 0, DisplayName = "bat cache")]
    [DataRow("csv", new[] { "in2csv", "DIR/book.xlsx" }, 0, DisplayName = "in2csv")]
    [DataRow("data", new[] { "--icsv", "--ojson", "cat", "DIR/data.csv" }, 0, DisplayName = "mlr cat")]
    public void Run_CommandLineThatOnlyReads_Works(string name, string[] arguments, int expected)
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-allowed-");
        try
        {
            Fill(directory);

            (int exitCode, string error) = Run(name, arguments, directory);

            Assert.AreEqual(string.Empty, error);
            Assert.AreEqual(expected, exitCode);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static void Fill(DirectoryInfo directory)
    {
        File.WriteAllText(Path.Combine(directory.FullName, "data.csv"), "a\nx\n");
        File.WriteAllText(Path.Combine(directory.FullName, "empty.db"), string.Empty);
        File.WriteAllText(Path.Combine(directory.FullName, "log.yaml"), $"log-file: '{Path.Combine(directory.FullName, "new.txt")}'\n");
        File.WriteAllText(Path.Combine(directory.FullName, "snip-assets.bin"), "snip view cache\n");
        File.WriteAllBytes(Path.Combine(directory.FullName, "book.xlsx"), XlsxFixture.Book);
    }

    private static string[] Contents(DirectoryInfo directory) =>
        [.. directory.EnumerateFileSystemInfos("*", SearchOption.AllDirectories)
            .Select(entry => entry is FileInfo ? $"{entry.Name} {Convert.ToHexString(File.ReadAllBytes(entry.FullName))}" : entry.Name)
            .Order(StringComparer.Ordinal)];

    private (int ExitCode, string Error) Run(string name, string[] arguments, DirectoryInfo directory)
    {
        bool isWindows = OperatingSystem.IsWindows();
        string[] actual = [.. arguments.Select(argument => new StringBuilder(argument)
            .Replace("DIR", directory.FullName.Replace('\\', '/'))
            .Replace("SHELL", isWindows ? "cmd" : "sh")
            .Replace("FLAG", isWindows ? "/c" : "-c")
            .ToString())];
        using StringReader input = new("a\nb\n");
        using StringWriter output = new();
        using StringWriter error = new();
        ISnipCommand command = CommandCatalogue.AllWithoutSideEffects.Single(candidate => candidate.Name == name);
        int exitCode = command.Run(new SnipInvocation(actual, input, output, error, TestContext.CancellationToken));
        return (exitCode, error.ToString());
    }
}
