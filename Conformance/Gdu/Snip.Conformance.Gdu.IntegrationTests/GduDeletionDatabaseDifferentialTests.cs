using System.Globalization;
using System.Runtime.Versioning;
using Snip.Conformance.PseudoTerminal;
using Snip.Fzf.Terminal.Model;
using Snip.Gdu.Storage.Sqlite;

namespace Snip.Conformance.Gdu;

/// <summary>
/// One program stores a scan with <c>--db</c>; the other lists it with <c>-r</c> in its terminal UI, deletes a directory and empties
/// a file. Both ways round, the database must then hold the same rows but for their ids.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class GduDeletionDatabaseDifferentialTests
{
    private const string Database = "items.sqlite";
    private const string ConfigFile = "gdu.yaml";

    // Deleting stays on; nothing else may start a program or open a file.
    private const string Configuration = "no-view-file: true\nno-spawn-shell: true\n";

    // Wide enough to show the path of the tree whole.
    private static readonly TerminalSize Size = new(Columns: 200, Rows: 40);

    // The first screen of a program just built can take a minute, while the virus scanner reads it.
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(3);

    private static readonly string[] HomeVariables = ["HOME", "USERPROFILE", "APPDATA", "LOCALAPPDATA", "XDG_CONFIG_HOME"];

    private static readonly string[] RemovedVariables =
        ["TERM", "COLORTERM", "NO_COLOR", "TCELL_TRUECOLOR", "TCELL_ALTSCREEN", "COLUMNS", "LINES", "BLOCK_SIZE", "BLOCKSIZE", "GDU_ALLOW_DELETE_WITH_FILTER"];

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [SupportedOSPlatform("windows")]
    public async Task DeleteAndEmpty_InTheOtherProgramsDatabase_LeavesTheSameRowsBothWaysRound()
    {
        string? gdu = UpstreamEnvironment.Find("gdu", Environment.GetEnvironmentVariable);
        if (gdu is null)
        {
            Assert.Inconclusive($"gdu is not installed: set {UpstreamEnvironment.VariableName("gdu")} with Set-DifferentialEnvironment.ps1.");
        }

        Program upstream = new(gdu, []);
        Program snip = new(Path.Combine(AppContext.BaseDirectory, "snip.exe"), ["disk"]);

        (string[] Stored, string[] Changed) snipChanges = await StoreAndChangeAsync(upstream, snip);
        (string[] Stored, string[] Changed) gduChanges = await StoreAndChangeAsync(snip, upstream);

        Assert.AreSequenceEqual(snipChanges.Stored, gduChanges.Stored, "the rows as stored");
        Assert.AreSequenceEqual(gduChanges.Changed, snipChanges.Changed, "the rows after the changes");
        Assert.AreSequenceEqual(
            [".", "emptied.bin", "kept", "kept/c.bin"],
            snipChanges.Changed.Select(row => row.Split('|')[0]),
            "what is left");
        Assert.StartsWith("emptied.bin|0|0|", snipChanges.Changed[1]);
    }

    [SupportedOSPlatform("windows")]
    private async Task<(string[] Stored, string[] Changed)> StoreAndChangeAsync(Program storer, Program changer)
    {
        using MarkedTemporaryTree tree = MarkedTemporaryTree.Create();

        // As GduScreens does: the space a compressed file occupies changes until the disk has written it.
        await new ChildProcessRunner().RunAsync(
            new ProcessCommand(Path.Combine(Environment.SystemDirectory, "compact.exe"), ["/u", tree.RootPath], tree.RootPath), TestContext.CancellationToken);
        new FixtureTreeBuilder()
            .AddFileOfSize("doomed/a.bin", 60000)
            .AddFileOfSize("doomed/sub/b.bin", 30000)
            .AddFileOfSize("emptied.bin", 40000)
            .AddFileOfSize("kept/c.bin", 5000)
            .WriteTo(tree.TreePath);
        File.WriteAllText(Path.Combine(tree.RootPath, ConfigFile), Configuration);
        string database = Path.Combine(tree.RootPath, Database);

        ProcessResult scan = await new ChildProcessRunner().RunAsync(CommandFor(storer, tree, "--db", database, "-npa"), TestContext.CancellationToken);
        Assert.AreEqual(0, scan.ExitCode, "the storing scan");
        string[] stored = ReadRows(database, tree.TreePath);

        ConPtySession session = ConPtySession.Start(CommandFor(changer, tree, "--db", database, "-r", "--no-confirm-quit"), Size);
        await using (GduDeletingScreen screen = new(session, tree, Timeout, TestContext.CancellationToken))
        {
            await screen.ShowAsync("kept");

            // The largest is selected: the directory, and once it is gone the file.
            await screen.DeleteSelectedAsync("doomed");
            await screen.EmptySelectedAsync("emptied.bin");
            await screen.QuitAsync();
        }

        Assert.IsFalse(Directory.Exists(Path.Combine(tree.TreePath, "doomed")), "the deleted directory");
        Assert.AreEqual(0, new FileInfo(Path.Combine(tree.TreePath, "emptied.bin")).Length, "the emptied file");
        Assert.AreEqual(5000, new FileInfo(Path.Combine(tree.TreePath, "kept", "c.bin")).Length, "the file left alone");
        return (stored, ReadRows(database, tree.TreePath));
    }

    // Each row of the items table as its path below the root and its other columns, without the ids, in path order.
    private static string[] ReadRows(string database, string treePath)
    {
        using FileStream stream = File.OpenRead(database);
        SqliteDatabaseReader reader = new(stream);
        Assert.AreEqual(treePath, reader.ReadTable("metadata").Single(row => (string?)row.Values[0] == "top_dir_path").Values[1], "the stored root");

        Dictionary<long, object?[]> rows = reader.ReadTable("items").ToDictionary(row => row.RowId, row => row.Values);
        return [.. rows.Values.Select(row => (Path: PathOf(rows, row), Columns: row.Skip(3).Select(value => Convert.ToString(value, CultureInfo.InvariantCulture))))
            .OrderBy(row => row.Path, StringComparer.Ordinal)
            .Select(row => $"{row.Path}|{string.Join('|', row.Columns)}")];
    }

    // The columns are id, parent_id and name; the root's name differs from one temporary tree to the next only in its parents.
    private static string PathOf(Dictionary<long, object?[]> rows, object?[] row)
    {
        List<string> names = [];
        for (object?[] below = row; below[1] is long parent; below = rows[parent])
        {
            names.Insert(0, (string)below[2]!);
        }

        return names.Count == 0 ? "." : string.Join('/', names);
    }

    // Nothing of the developer's reaches the program: no config file, home or colour setting.
    private static ProcessCommand CommandFor(Program program, MarkedTemporaryTree tree, params string[] options) =>
        new(program.Path, [.. program.Subcommand, "--config-file", Path.Combine(tree.RootPath, ConfigFile), .. options, tree.TreePath], tree.TreePath)
        {
            Environment = HomeVariables.Select(name => (Name: name, Value: (string?)tree.RootPath))
                .Concat(RemovedVariables.Select(name => (Name: name, Value: (string?)null)))
                .ToDictionary(variable => variable.Name, variable => variable.Value),
        };

    private sealed record Program(string Path, string[] Subcommand);
}
