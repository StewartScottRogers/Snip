namespace Snip.Eza;

/// <summary>Pins which FILEs <c>snip list -T</c> draws, and that <c>-l -G</c> wins over <c>-T</c>, as measured on eza 0.23.5.</summary>
[TestClass]
public sealed class EzaTreeArgumentTests
{
    private static readonly char Separator = Path.DirectorySeparatorChar;
    private static readonly string[] SizesOnly = ["-l", "--no-permissions", "--no-user", "--no-time", "--no-quotes"];

    [TestMethod]
    [DataRow("-f")]
    [DataRow("-f", "-D")]
    [DataRow("-f", "--show-symlinks")]
    [DataRow("-f", "-L", "1")]
    [DataRow("-I", "src")]
    public void Run_TreeOfADirectoryLeftOut_PrintsNothing(params string[] options)
    {
        using EzaFixture fixture = new();

        (int exitCode, string output, string error) = fixture.Run(["-T", .. options, fixture.PathOf("src")]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    [DataRow("-f")]
    [DataRow("-I", "src")]
    public void Run_TreeOfADirectoryLeftOutAndAFile_PrintsTheFile(params string[] options)
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.Run(["-T", "--no-quotes", .. options, fixture.PathOf("src"), fixture.PathOf("a.txt")]);

        Assert.AreEqual($"{fixture.Root}{Separator}a.txt\n", output);
    }

    [TestMethod]
    public void Run_TreeOfOnlyDirectories_KeepsAFileArgument()
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.Run("-T", "-D", "--no-quotes", fixture.PathOf("a.txt"));

        Assert.AreEqual($"{fixture.Root}{Separator}a.txt\n", output);
    }

    // Measured: "eza -T -f --follow-symlinks -L1 dl" draws the link and everything in the directory it leads to.
    [TestMethod]
    public void Run_TreeOfOnlyFilesFollowingALinkToADirectory_DrawsEverythingBelowIt()
    {
        using EzaFixture fixture = new();
        string link = fixture.PathOf("dl");
        fixture.LinkDirectory(link, "src");

        (_, string output, _) = fixture.Run("-T", "-f", "--no-symlinks", "--follow-symlinks", "-L", "1", "--no-quotes", link);

        Assert.AreEqual($"{link} -> src\n├── main.rs\n└── sub\n", output);
        Assert.AreEqual($"{link} -> src\n", fixture.Run("-T", "-f", "--no-quotes", link).Output);
    }

    [TestMethod]
    [DataRow("-  empty    0  main.rs\n", "-w", "200")]
    [DataRow("- empty\n0 main.rs\n")]
    [DataRow("0  main.rs\n", "-w", "200", "-f")]
    [DataRow("-  empty    0  main.rs\n", "-w", "200", "-L", "0")]
    public void Run_LongGridAndTree_ListsTheDirectoryAsWithoutTree(string expected, params string[] options)
    {
        using EzaFixture fixture = new();
        Directory.CreateDirectory(fixture.PathOf("src", "empty"));

        (int exitCode, string output, _) = fixture.Run([.. SizesOnly, "-G", "-T", "-I", "sub", .. options, fixture.PathOf("src")]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(output, fixture.Run([.. SizesOnly, "-G", "-I", "sub", .. options, fixture.PathOf("src")]).Output);
    }

    [TestMethod]
    public void Run_LongGridAndTreeOfAFile_LeavesTwoSpacesBeforeItsName()
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.Run([.. SizesOnly, "-G", "-T", "-w", "200", fixture.PathOf("a.txt")]);

        Assert.AreEqual($"6  {fixture.Root}{Separator}a.txt\n", output);
    }

    [TestMethod]
    public void Run_LongGridAndTreeWithRecursion_ListsEachDirectory()
    {
        using EzaFixture fixture = new();

        (_, string output, _) = fixture.Run([.. SizesOnly, "-G", "-T", "-R", "-w", "200", fixture.PathOf("src")]);

        Assert.AreEqual($"0  main.rs    -  sub\n\n{fixture.PathOf("src", "sub")}:\n0  lib.rs\n", output);
    }

    // Measured: "eza -l -T --loc=percent -f s b.c" and "-I s" give b.c 100.0% of the code, where without them it has its share.
    [TestMethod]
    [DataRow("-f")]
    [DataRow("-I", "src")]
    public void Run_TreeWithCodeShares_CountsOnlyTheArgumentsDrawn(params string[] options)
    {
        using EzaFixture fixture = new();
        File.WriteAllText(fixture.PathOf("src", "main.rs"), "a\nb\nc\n");
        File.WriteAllText(fixture.PathOf("b.c"), "int x;\n");

        (_, string output, _) = fixture.Run([.. SizesOnly, "--no-filesize", "-T", "--loc=percent", .. options, fixture.PathOf("src"), fixture.PathOf("b.c")]);

        Assert.AreEqual($"C 100.0% {fixture.PathOf("b.c")}\n", output);
    }
}
