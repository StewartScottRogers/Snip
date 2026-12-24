namespace Snip.Eza;

/// <summary>
/// Pins that <c>snip list</c> prints entries that sort alike in the order their directory gives them off Windows, as measured on eza
/// 0.23.5. Every expected order is read from the directory, because it is the file system's own.
/// </summary>
[TestClass]
[OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
public sealed class EzaDirectoryOrderTests
{
    [TestMethod]
    [DataRow("-s", "none")]
    [DataRow("-s", "none", "-r")]
    [DataRow("-s", "size")]
    [DataRow("-s", "size", "-r")]
    [DataRow("-s", "date")]
    [DataRow("-s", "date", "-r")]
    [DataRow("-s", "age")]
    [DataRow("-s", "none", "-l", "--no-permissions", "--no-filesize", "--no-user", "--no-time")]
    public void Run_EntriesThatSortAlike_KeepTheDirectorysOrder(params string[] options)
    {
        using EzaFixture fixture = new();
        string[] order = AddFiles(fixture, "empty");

        Assert.AreEqual(Lines(order), Run(fixture, [.. options, "-1", fixture.PathOf("empty")]));
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Run_NoSortWithDirectoriesFirst_KeepsTheDirectorysOrderInEachGroup(bool reverse)
    {
        using EzaFixture fixture = new();
        AddFiles(fixture, "empty");
        foreach (int number in Enumerable.Range(0, 10))
        {
            Directory.CreateDirectory(fixture.PathOf("empty", $"d{number * 3 % 10}"));
        }

        string[] order = OrderOf(fixture, "empty");
        string[] expected = [.. order.Where(name => name.StartsWith('d')), .. order.Where(name => !name.StartsWith('d'))];

        Assert.AreEqual(Lines(expected), Run(fixture, ["-1", "-s", "none", "--group-directories-first", .. reverse ? ["-r"] : Array.Empty<string>(), fixture.PathOf("empty")]));
    }

    [TestMethod]
    public void Run_NoSortWithAll_ListsHiddenEntriesWhereTheDirectoryHasThem()
    {
        using EzaFixture fixture = new();
        string[] order = AddFiles(fixture, "empty", ".h");

        Assert.AreEqual(Lines(order), Run(fixture, "-1a", "-s", "none", fixture.PathOf("empty")));
        Assert.AreEqual(string.Empty, Run(fixture, "-1", "-s", "none", fixture.PathOf("empty")));
    }

    [TestMethod]
    public void Run_NoSortInATreeAndARecursion_KeepsEachDirectorysOrder()
    {
        using EzaFixture fixture = new();
        string[] order = AddFiles(fixture, "src", "n");
        string directory = fixture.PathOf("src");
        string[] all = OrderOf(fixture, "src");

        string[] tree = Run(fixture, "-T", "-L", "1", "-s", "none", directory).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        string recursion = Run(fixture, "-1R", "-s", "none", fixture.Root);

        CollectionAssert.AreEqual(all, tree.Skip(1).Select(line => line[4..]).ToArray());
        CollectionAssert.IsSubsetOf(order, all);
        Assert.Contains($"src':\n{Lines(all)}", recursion);
    }

    [TestMethod]
    public void Run_NoSortReversed_ReversesATreeAndTheOrderOfARecursionsSectionsButNoListing()
    {
        using EzaFixture fixture = new();
        foreach (int number in Enumerable.Range(0, 10))
        {
            Directory.CreateDirectory(fixture.PathOf("empty", $"d{number * 3 % 10}"));
        }

        string directory = fixture.PathOf("empty");
        string[] order = OrderOf(fixture, "empty");
        string[] reversed = [.. order.Reverse()];

        string[] tree = Run(fixture, "-T", "-s", "none", "-r", directory).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        string recursion = Run(fixture, "-1R", "-s", "none", "-r", directory);

        CollectionAssert.AreEqual(reversed, tree.Skip(1).Select(line => line[4..]).ToArray());
        Assert.AreEqual(Lines(order) + string.Concat(reversed.Select(name => $"\n'{directory}/{name}':\n")), recursion);
    }

    [TestMethod]
    [DataRow("none")]
    [DataRow("size")]
    public void Run_AnEmptyDirectory_PrintsNothing(string field)
    {
        using EzaFixture fixture = new();

        Assert.AreEqual(string.Empty, Run(fixture, "-1", "-s", field, fixture.PathOf("empty")));
    }

    // One size and one time each, and enough of them that no file system is likely to give them by name.
    private static string[] AddFiles(EzaFixture fixture, string directory, string prefix = "n")
    {
        foreach (int number in Enumerable.Range(0, 40))
        {
            string path = fixture.PathOf(directory, $"{prefix}{number * 7 % 40}");
            File.WriteAllText(path, "x");
            File.SetLastWriteTimeUtc(path, EzaFixture.FileTime.UtcDateTime);
        }

        return [.. OrderOf(fixture, directory).Where(name => name.StartsWith(prefix, StringComparison.Ordinal))];
    }

    private static string[] OrderOf(EzaFixture fixture, string directory) =>
        [.. Directory.GetFileSystemEntries(fixture.PathOf(directory)).Select(path => Path.GetFileName(path))];

    private static string Lines(string[] names) => string.Concat(names.Select(name => name + "\n"));

    private static string Run(EzaFixture fixture, params string[] arguments)
    {
        (int exitCode, string output, string error) = fixture.Run(arguments);
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, error);
        return output;
    }
}
