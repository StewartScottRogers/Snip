namespace Snip.Bat;

/// <summary>Bat.md's "Plain output (not a terminal)" table, row by row.</summary>
public sealed partial class BatCommandTests
{
    [TestMethod]
    [DataRow("a.txt")]
    [DataRow("--color=never a.txt")]
    [DataRow("-p a.txt")]
    [DataRow("-pp a.txt")]
    [DataRow("-P a.txt")]
    [DataRow("-u a.txt")]
    [DataRow("-E a.txt")]
    [DataRow("--pager=builtin a.txt")]
    public void Run_PlainOutput_WritesTheBytesAsTheyAre(string arguments)
    {
        BatRunResult result = new BatTestSystem().Run(arguments.Split(' '));

        Assert.AreEqual(new BatRunResult(0, "a\nb\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_NumberWithoutColour_ShowsTheNumberColumnEvenWhenPiped()
    {
        BatRunResult result = new BatTestSystem().Run("-n", "--color=never", "a.txt");

        Assert.AreEqual(new BatRunResult(0, "   1 a\n   2 b\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_BinaryFileUndecorated_WritesItsContentAsItIs()
    {
        BatRunResult result = new BatTestSystem().Run("b.bin");

        Assert.AreEqual(new BatRunResult(0, "x\0y", string.Empty), result);
    }

    [TestMethod]
    public void Run_StandardInput_IsReadWithNoFileOrADash()
    {
        BatRunResult none = new BatTestSystem { StandardInput = "q" }.Run();
        BatRunResult dash = new BatTestSystem { StandardInput = "q" }.Run("-", "a.txt");
        BatRunResult twice = new BatTestSystem { StandardInput = "q" }.Run("-", "-");

        Assert.AreEqual(new BatRunResult(0, "q", string.Empty), none);
        Assert.AreEqual(new BatRunResult(0, "qa\nb\n", string.Empty), dash);
        Assert.AreEqual(new BatRunResult(0, "q", string.Empty), twice);
    }

    [TestMethod]
    public void Run_SqueezeBlank_SqueezesBlankRunsToOne()
    {
        BatRunResult result = new BatTestSystem().Run("-s", "s.txt");

        Assert.AreEqual(new BatRunResult(0, "a\n\nb\tc\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_ShowAll_DrawsTabsAndLineFeeds()
    {
        BatRunResult result = new BatTestSystem().Run("-A", "s.txt");

        Assert.AreEqual(new BatRunResult(0, "a␊\n␊\n␊\n␊\nb├─┤c␊\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_SeveralLineRanges_PrintsTheirLinesWithTabsNotExpanded()
    {
        BatRunResult result = new BatTestSystem().Run("-r", "1:1", "-r", "5", "s.txt");

        Assert.AreEqual(new BatRunResult(0, "a\nb\tc\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_OpenEndedLineRange_PrintsFromItsStart()
    {
        BatRunResult result = new BatTestSystem().Run("-r", "2:", "a.txt");

        Assert.AreEqual(new BatRunResult(0, "b\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_HighlightLineWithoutColour_ChangesNothing()
    {
        BatRunResult result = new BatTestSystem().Run("-H", "1", "a.txt");

        Assert.AreEqual(new BatRunResult(0, "a\nb\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_KnownLanguageUndecorated_WritesTheBytesAsTheyAre()
    {
        BatRunResult result = new BatTestSystem().Run("-l", "rust", "a.txt");

        Assert.AreEqual(new BatRunResult(0, "a\nb\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_DiffWithChanges_PrintsTheChangedLinesWithTheirContext()
    {
        BatTestSystem system = new();
        system.Files["t.txt"] = "1\n2\n3\n4\n5\n6\n7\n8\n9\n"u8.ToArray();
        system.Changes["t.txt"] = new Dictionary<int, Decorations.Changes.LineChange> { [2] = Decorations.Changes.LineChange.Modified, [8] = Decorations.Changes.LineChange.Added };

        BatRunResult result = system.Run("-d", "--diff-context", "1", "t.txt");

        Assert.AreEqual(new BatRunResult(0, "1\n2\n3\n7\n8\n9\n", string.Empty), result);
    }

    [TestMethod]
    public void Run_DiffWithoutChanges_PrintsNothingForTheInput()
    {
        BatRunResult file = new BatTestSystem().Run("-d", "a.txt");
        BatRunResult input = new BatTestSystem { StandardInput = "q\n" }.Run("-d");

        Assert.AreEqual(new BatRunResult(0, string.Empty, string.Empty), file);
        Assert.AreEqual(new BatRunResult(0, string.Empty, string.Empty), input);
    }
}
