using Snip.Command.Abstractions;

namespace Snip.Gdu;

/// <summary><c>snip disk --db</c> and <c>--read-from-storage</c> over fixture t, with the database in a temporary directory.</summary>
[TestClass]
public sealed class GduDatabaseTests : IDisposable
{
    private const string ListingOfT = "   11.7 KiB /a\n      600 B /.h\n        2 B /c\n";

    private readonly GduTestMachine _machine = new();
    private readonly string _directory = Directory.CreateTempSubdirectory("snip-gdu-db-").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private string DatabasePath => Path.Join(_directory, "x.sqlite");

    [TestMethod]
    public void Run_StoredScan_IsListedBackThoughTheDiskChanged()
    {
        AssertPrints(ListingOfT, "-np", "--db", DatabasePath, "t");

        _machine.Disk.AddFile("/work/t/new", 1);

        AssertPrints(ListingOfT, "-np", "--db", DatabasePath, "-r", "t");
        AssertPrints(" 12.3 KiB t\n", "-nps", "--db", DatabasePath, "-r", "t");
        AssertPrints(" 12.3 KiB t\n", "-nps", "--db", DatabasePath, "-r", "--type", "json", "t");
        AssertPrints(ListingOfT.Replace("        2 B /c\n", "        2 B new\n        2 B /c\n", StringComparison.Ordinal), "-np", "--db", DatabasePath, "t");
    }

    [TestMethod]
    public void Run_ReadFromStorageWithOutputFile_ExportsTheStoredScan()
    {
        (_, string scanned, _) = _machine.Run("-np", "--db", DatabasePath, "-o", "-", "t");

        AssertPrints(scanned, "-np", "--db", DatabasePath, "-r", "-o", "-", "t");
        StringAssert.Contains(scanned, "{\"name\":\"two.json\",\"asize\":5000,\"dsize\":10000,");
    }

    [TestMethod]
    public void Run_InputFile_LeavesTheDatabaseAsItIs()
    {
        AssertPrints(ListingOfT, "-np", "--db", DatabasePath, "t");

        AssertFails("opening input file: open in.json: no such file or directory", "-np", "--db", DatabasePath, "-f", "in.json");

        AssertPrints(ListingOfT, "-np", "--db", DatabasePath, "-r", "t");
    }

    [TestMethod]
    public void Run_ReadFromStorageOfAnotherPath_Fails()
    {
        AssertPrints(ListingOfT, "-np", "--db", DatabasePath, "t");

        const string Error = "reading stored analysis: the database holds no analysis of /work/t/c/x.yaml, it holds the analysis of /work/t";
        AssertFails(Error, "-np", "--db", DatabasePath, "-r", "--since", "2030-01-01", "t/c/x.yaml");
        AssertFails(Error, "-np", "--db", DatabasePath, "-r", "-o", "-", "t/c/x.yaml");
    }

    [TestMethod]
    public void Run_DatabaseMissing_FailsBeforeTheRootsAreCounted()
    {
        AssertFails($"reading the database: stat {DatabasePath}: no such file or directory", "-np", "--db", DatabasePath, "-r", "t/a", "t/c");
        AssertFails("--db accepts only one directory to scan", "-np", "--db", DatabasePath, "t/a", "t/c");
        AssertFails("--sequential and --db cannot be used at once", "-np", "--db", DatabasePath, "--sequential", "t");
        AssertFails("--read-from-storage requires --db", "-np", "-r", "t");
        Assert.IsFalse(File.Exists(DatabasePath));
    }

    [TestMethod]
    public void Run_AnotherFileAtTheDatabasesPath_IsRefusedAndKept()
    {
        File.WriteAllText(DatabasePath, "mine");

        AssertFails($"refusing to use {DatabasePath} as the database: it is not an SQLite database", "-np", "--db", DatabasePath, "t");

        Assert.AreEqual("mine", File.ReadAllText(DatabasePath));
    }

    [TestMethod]
    public void Run_DatabaseInTheTerminalUi_StoresTheScanAndBrowsesItBack()
    {
        _machine.OutputIsTerminal = true;

        Assert.AreEqual(0, _machine.Run("--db", DatabasePath, "t").ExitCode);
        _machine.Disk.AddFile("/work/t/later", 900000);
        Assert.AreEqual(0, _machine.Run("--db", DatabasePath, "-r", "t").ExitCode);

        Assert.IsFalse(_machine.Terminal.Written.Contains("later", StringComparison.Ordinal));
        AssertPrints(ListingOfT, "-npc", "--db", DatabasePath, "-r", "t");
    }

    /// <summary>The scan waits in its last directory until Ctrl+C has stopped it.</summary>
    [TestMethod]
    public void Run_ScanStoppedInTheTerminalUi_IsStoredAsStoppedAndListedBack()
    {
        _machine.OutputIsTerminal = true;
        _machine.Terminal.WaitsFor = "Scanning";
        _machine.Terminal.Keys = "\u0003";
        _machine.Terminal.LaterSteps.Enqueue(new("topp", string.Empty));
        _machine.Terminal.LaterSteps.Enqueue(new("Sorting", "q"));
        using ManualResetEventSlim isStopping = new();
        int steps = 0;
        _machine.Terminal.BeforeKeys = () =>
        {
            if (++steps == 2)
            {
                isStopping.Set();
            }
        };
        _machine.Disk.OnReadDirectory = path =>
        {
            if (path == "/work/t/a/b")
            {
                isStopping.Wait();
            }
        };

        Assert.AreEqual(0, _machine.Run("--db", DatabasePath, "t").ExitCode);

        _machine.Disk.OnReadDirectory = _ => { };
        (int exitCode, string listing, string error) = _machine.Run("-npc", "--db", DatabasePath, "-r", "t");
        Assert.AreEqual((0, string.Empty), (exitCode, error));
        Assert.IsFalse(listing.Contains("11.7 KiB", StringComparison.Ordinal));
        StringAssert.Contains(File.ReadAllText(DatabasePath), "\"stopped\"");
    }

    private void AssertPrints(string expected, params string[] arguments) =>
        Assert.AreEqual((0, expected, string.Empty), _machine.Run(arguments));

    private void AssertFails(string message, params string[] arguments) =>
        Assert.AreEqual((1, string.Empty, $"Error: {message}\n"), _machine.Run(arguments));
}
