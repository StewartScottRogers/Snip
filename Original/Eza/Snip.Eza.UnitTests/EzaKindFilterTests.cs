namespace Snip.Eza;

/// <summary>Pins what <c>-f</c>, <c>-D</c>, <c>--show-symlinks</c> and <c>--no-symlinks</c> list together, with <c>-R</c> and without, as measured on eza 0.23.5.</summary>
[TestClass]
public sealed class EzaKindFilterTests
{
    private const string Everything = "a.txt\nbig.bin\ndl -> src\nempty\nsrc\n";

    [TestMethod]
    [DataRow]
    [DataRow("-D")]
    [DataRow("--show-symlinks")]
    [DataRow("--no-symlinks")]
    [DataRow("--show-symlinks", "--no-symlinks")]
    public void Run_RecurseOnlyFiles_WalksIntoTheDirectoriesItDoesNotName(params string[] options)
    {
        using EzaFixture fixture = WithLink();

        (int exitCode, string output, string error) = fixture.Run(["-1", "-R", "-f", "--no-quotes", .. options, fixture.Root]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(
            $"a.txt\nbig.bin\ndl -> src\n\n{fixture.PathOf("empty")}:\n\n{fixture.PathOf("src")}:\nmain.rs\n\n{fixture.PathOf("src", "sub")}:\nlib.rs\n",
            output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    [DataRow("a.txt\nbig.bin\n", "-f")]
    [DataRow("a.txt\nbig.bin\n", "-f", "--show-symlinks")]
    [DataRow(Everything, "-f", "--no-symlinks")]
    [DataRow(Everything, "-f", "--show-symlinks", "--no-symlinks")]
    [DataRow(Everything, "-f", "-D")]
    [DataRow("dl -> src\nempty\nsrc\n", "-D", "--show-symlinks")]
    [DataRow("empty\nsrc\n", "-D", "--no-symlinks")]
    [DataRow(Everything, "-D", "--show-symlinks", "--no-symlinks")]
    [DataRow("a.txt\nbig.bin\nempty\nsrc\n", "--no-symlinks")]
    [DataRow(Everything, "--show-symlinks", "--no-symlinks")]
    public void Run_KindFiltersWithoutRecursion_ListWhatEzaLists(string expected, params string[] options)
    {
        using EzaFixture fixture = WithLink();

        (int exitCode, string output, _) = fixture.Run(["-1", "--no-quotes", .. options, fixture.Root]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    [DataRow("main.rs\n", "-f")]
    [DataRow(".\n..\nsub\n", "-D")]
    [DataRow(".\n..\nmain.rs\nsub\n", "-f", "-D")]
    [DataRow("..\nmain.rs\nsub\n", "-I", ".")]
    public void Run_AllTwiceWithAKindFilter_FiltersDotAndDotDotAsDirectories(string expected, params string[] options)
    {
        using EzaFixture fixture = new();

        Assert.AreEqual(expected, fixture.Run(["-1", "-aa", .. options, fixture.PathOf("src")]).Output);
    }

    [TestMethod]
    [DataRow("main.rs\n", "-f")]
    [DataRow(". -> src\nmain.rs\n", "-f", "--show-symlinks")]
    public void Run_AllTwiceOfALinkWithAKindFilter_FiltersDotAsALink(string expected, params string[] options)
    {
        using EzaFixture fixture = WithLink();

        string output = fixture.Run(["-1", "-aa", "--no-quotes", .. options, fixture.PathOf("dl")]).Output;

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Run_AllTwiceRecurseOnlyFilesBelowALinkOffWindows_LeavesOutDotDot() => AssertRecursionBelowALink(string.Empty);

    // Measured: Windows takes dl\sub\.. for dl, which is a link, so eza lists it there as it does the . of dl.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Run_AllTwiceRecurseOnlyFilesBelowALinkOnWindows_ListsDotDotAsTheLink() => AssertRecursionBelowALink(".. -> src\n");

    private static void AssertRecursionBelowALink(string dotDotLine)
    {
        using EzaFixture fixture = WithLink();
        string link = fixture.PathOf("dl");
        string below = fixture.PathOf("dl", "sub");
        fixture.LinkTexts[Path.Join(below, "..")] = "src";

        string output = fixture.Run("-1", "-aa", "-R", "-f", "--no-quotes", link).Output;

        Assert.AreEqual($". -> src\nmain.rs\n\n{below}:\n{dotDotLine}lib.rs\n", output);
    }

    private static EzaFixture WithLink()
    {
        EzaFixture fixture = new();
        fixture.LinkDirectory(fixture.PathOf("dl"), "src");
        return fixture;
    }
}
