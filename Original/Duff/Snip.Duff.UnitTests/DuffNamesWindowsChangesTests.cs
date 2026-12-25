namespace Snip.Duff;

/// <summary>A cluster of files that are not copies can cost a file, so each name must open its own file (ADR-0382).</summary>
[TestClass]
[OSCondition(OperatingSystems.Windows)]
public sealed class DuffNamesWindowsChangesTests
{
    private static readonly DuffRun NoCluster = new(0, string.Empty, string.Empty);

    [TestMethod]
    [DataRow("a", "a.")]
    [DataRow("a", "a ")]
    [DataRow("a", "a. .")]
    [DataRow("a.", "a..")]
    [DataRow(@"d\f", @"d.\f")]
    [DataRow(@"d\f", @"d \f")]
    [DataRow("x", "NUL")]
    [DataRow("x", "aux.txt")]
    public void NeighboursWithDifferentText_AreNoCluster_HoweverTheyAreNamed(string first, string second)
    {
        using ExactNameFolder folder = new ExactNameFolder().Add(first, "one-1").Add(second, "two-2");
        string[] names = [$@"{folder.FullName}\{first}", $@"{folder.FullName}\{second}"];

        Assert.AreEqual(NoCluster, Run(string.Empty, ["-r", folder.FullName]));
        Assert.AreEqual(NoCluster, Run(string.Empty, ["-r", folder.ExactName]));
        Assert.AreEqual(NoCluster, Run(string.Empty, names));
        Assert.AreEqual(NoCluster, Run(string.Empty, ["-t", .. names]));
        Assert.AreEqual(NoCluster, Run(string.Empty, ["-l", "0", .. names]));
        Assert.AreEqual(NoCluster, Run(string.Empty, ["-p", .. names]));
        Assert.AreEqual(NoCluster, Run(string.Join("\r\n", names), []));
        Assert.AreEqual(NoCluster, Run(string.Join('\0', names), ["-0"]));
    }

    [TestMethod]
    [DataRow("a", "a.")]
    [DataRow("a", "a ")]
    [DataRow("d", @"d.\f")]
    [DataRow("x", "NUL")]
    public void NeighboursWithTheSameText_AreOneCluster_PrintedAsNamed(string first, string second)
    {
        using ExactNameFolder folder = new ExactNameFolder().Add(first, "same").Add(second, "same");
        string[] names = [$"{folder.FullName}/{first}", $"{folder.FullName}/{second.Replace('\\', '/')}"];
        DuffRun cluster = new(0, $"2\n{names[0]}\n{names[1]}\n", string.Empty);

        Assert.AreEqual(cluster, Run(string.Empty, names));
        Assert.AreEqual(cluster, Run(string.Empty, ["-p", .. names]));
        Assert.AreEqual(cluster, Run(string.Join('\n', names), ["-t"]));
        DuffRun walk = Run(string.Empty, ["-r", folder.FullName]);
        CollectionAssert.AreEquivalent(new[] { "2", names[0], names[1], string.Empty }, walk.Output.Split('\n'));
    }

    [TestMethod]
    public void NeighboursOfDifferentSize_AreNotComparedByTheOthersSize()
    {
        using ExactNameFolder folder = new ExactNameFolder().Add("a", "short").Add("a.", "much longer").Add("b", "much longer");

        DuffRun run = Run(string.Empty, [$"{folder.FullName}/a", $"{folder.FullName}/a.", $"{folder.FullName}/b"]);

        Assert.AreEqual(new DuffRun(0, $"2\n{folder.FullName}/a.\n{folder.FullName}/b\n", string.Empty), run);
    }

    [TestMethod]
    [DataRow("a.")]
    [DataRow("a ")]
    [DataRow("a. .")]
    public void ANameNoFileHas_IsNotReadAsItsNeighbour(string name)
    {
        using ExactNameFolder folder = new ExactNameFolder().Add("a", "same");
        string gone = $"{folder.FullName}/{name}";

        DuffRun run = Run(string.Empty, [$"{folder.FullName}/a", gone]);

        Assert.AreEqual(new DuffRun(0, string.Empty, $"duff: {gone}: No such file or directory\n"), run);
    }

    [TestMethod]
    public void ALinkToANameThatEndsInADot_IsFollowedToThatFile()
    {
        using ExactNameFolder folder = new ExactNameFolder().Add("a", "short").Add("a.", "much longer").Add("b", "much longer");
        File.CreateSymbolicLink($@"{folder.ExactName}\link", $@"{folder.ExactName}\a.");

        DuffRun run = Run(string.Empty, ["-H", $"{folder.FullName}/link", $"{folder.FullName}/a", $"{folder.FullName}/b"]);

        Assert.AreEqual(new DuffRun(0, $"2\n{folder.FullName}/link\n{folder.FullName}/b\n", string.Empty), run);
    }

    [TestMethod]
    public void AStream_IsACopyOfItsFileOnlyWhenTheTextIsTheSame()
    {
        using ExactNameFolder folder = new ExactNameFolder().Add("a", "one-1").Add("a:other", "two-2").Add("a:same", "one-1").Add("a:long", "much longer");
        string file = $"{folder.FullName}/a";
        File.CreateSymbolicLink($@"{folder.ExactName}\link", $@"{folder.ExactName}\a:other");

        Assert.AreEqual(NoCluster, Run(string.Empty, [file, $"{file}:other", $"{file}:long"]));
        Assert.AreEqual(NoCluster, Run(string.Empty, ["-H", file, $"{folder.FullName}/link"]));
        Assert.AreEqual(new DuffRun(0, $"2\n{file}\n{file}:same\n", string.Empty), Run(string.Empty, [file, $"{file}:same"]));
    }

    [TestMethod]
    public void TheUnnamedStream_IsTheFileItself()
    {
        using ExactNameFolder folder = new ExactNameFolder().Add("a", "one-1");
        string file = $"{folder.FullName}/a";

        Assert.AreEqual(new DuffRun(0, $"2\n{file}\n{file}::$DATA\n", string.Empty), Run(string.Empty, [file, $"{file}::$DATA"]));
        Assert.AreEqual(NoCluster, Run(string.Empty, ["-p", file, $"{file}::$DATA"]));
    }

    [TestMethod]
    public void APathOfMoreThan260Characters_IsRead()
    {
        string deep = string.Join('\\', Enumerable.Repeat(new string('p', 60), 6));
        using ExactNameFolder folder = new ExactNameFolder().Add($@"{deep}\a", "one-1").Add($@"{deep}\a.", "two-2").Add($@"{deep}\c", "two-2");

        DuffRun run = Run(string.Empty, ["-r", folder.FullName]);

        string parent = $"{folder.FullName}/{deep.Replace('\\', '/')}";
        Assert.AreEqual(string.Empty, run.Error);
        CollectionAssert.AreEquivalent(new[] { "2", $"{parent}/a.", $"{parent}/c", string.Empty }, run.Output.Split('\n'));
    }

    private static DuffRun Run(string input, string[] arguments) => DuffRun.Of(new DuffCommand(), input, ["-f", arguments.Contains("-0") ? string.Empty : "%n", .. arguments]);
}
