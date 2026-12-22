using Snip.Fzf.Finder.Loop;

namespace Snip.Fzf.Finder.History;

/// <summary>Every outcome was measured with fzf 0.76.0 on a pseudo-terminal (WSL, 2026-12-21).</summary>
[TestClass]
public sealed class FzfHistoryTests
{
    private readonly MemoryHistoryFiles files = new();

    [TestMethod]
    public void Open_MissingFile_CreatesItEmpty()
    {
        FzfHistory history = OpenAt(1000);

        Assert.AreEqual(string.Empty, files["h"]);
        Assert.AreEqual("typed", history.StepBack("typed"));
    }

    [TestMethod]
    public void Open_MissingFileThatCannotBeCreated_Throws()
    {
        files.Unwritable.Add("h");

        FzfHistoryException error = Assert.ThrowsExactly<FzfHistoryException>(() => OpenAt(1000));

        Assert.AreEqual("permission denied: h", error.Message);
    }

    [TestMethod]
    [DataRow("one\ntwo\n", "x", "one\ntwo\nx\n")]
    [DataRow("one\ntwo", "x", "one\ntwo\nx\n")]
    [DataRow("", "x", "x\n")]
    [DataRow("\n\none\n\ntwo\n\n\n", "x", "one\n\ntwo\nx\n")]
    [DataRow("one\r\n", "x", "one\r\nx\n")]
    [DataRow("ba\u00ffd\n", "x", "ba\u00ffd\nx\n")]
    [DataRow("one\n", "é", "one\n\u00c3\u00a9\n")]
    public void Add_AQuery_GoesLastAndLeavesOtherLinesAsTheyWere(string before, string query, string after)
    {
        files["h"] = before;

        OpenAt(1000).Add(query);

        Assert.AreEqual(after, files["h"]);
    }

    [TestMethod]
    public void Add_AQueryEqualToTheLastEntry_IsAddedAgainAsFzfDoes()
    {
        files["h"] = "a\n";

        OpenAt(1000).Add("a");

        Assert.AreEqual("a\na\n", files["h"]);
    }

    [TestMethod]
    public void Add_AnEmptyQuery_WritesNothing()
    {
        files["h"] = "one\ntwo\nthree";

        OpenAt(1).Add(string.Empty);

        Assert.AreEqual("one\ntwo\nthree", files["h"]);
        Assert.AreEqual(0, files.Writes);
    }

    [TestMethod]
    public void Add_MoreThanTheMaximum_DropsTheOldest()
    {
        files["h"] = "one\ntwo\nthree\n";

        OpenAt(2).Add("x");

        Assert.AreEqual("three\nx\n", files["h"]);
    }

    [TestMethod]
    public void Add_AFileThatCannotBeWritten_LeavesItWithoutAnError()
    {
        files["h"] = "one\n";
        FzfHistory history = OpenAt(1000);
        files.Unwritable.Add("h");

        history.Add("x");

        Assert.AreEqual("one\n", files["h"]);
    }

    [TestMethod]
    public void StepBack_PastTheOldest_StaysOnItWhateverTheMaximum()
    {
        files["h"] = "one\ntwo\n";
        FzfHistory history = OpenAt(1);

        Assert.AreEqual("two", history.StepBack("typ"));
        Assert.AreEqual("one", history.StepBack("two"));
        Assert.AreEqual("one", history.StepBack("one"));
    }

    [TestMethod]
    public void StepForward_PastTheNewest_StaysOnTheQueryTyped()
    {
        files["h"] = "one\ntwo\n";
        FzfHistory history = OpenAt(1000);
        history.StepBack("typ");
        history.StepBack("two");

        Assert.AreEqual("two", history.StepForward("one"));
        Assert.AreEqual("typ", history.StepForward("two"));
        Assert.AreEqual("typ", history.StepForward("typ"));
    }

    [TestMethod]
    public void StepBack_AnEditedEntry_KeepsTheEditButNotInTheFile()
    {
        files["h"] = "one\ntwo\n";
        FzfHistory history = OpenAt(1000);
        history.StepBack(string.Empty);
        history.StepBack("twoX");

        Assert.AreEqual("twoX", history.StepForward("one"));
        history.Add("twoX");
        Assert.AreEqual("one\ntwo\ntwoX\n", files["h"]);
    }

    [TestMethod]
    [DataRow("ba\u00ffd", "ba\uFFFDd")]
    [DataRow("\u00e2\u0082x", "\uFFFD\uFFFDx")]
    [DataRow("\u00c3\u00a9", "é")]
    [DataRow("one\r", "one\r")]
    public void StepBack_ALineOfBytes_ReadsAsGoReadsIt(string line, string text)
    {
        files["h"] = line + "\n";

        Assert.AreEqual(text, OpenAt(1000).StepBack(string.Empty));
    }

    [TestMethod]
    public void Open_WithoutHistory_OpensNothing()
    {
        Assert.IsNull(FzfHistory.Open(FinderRun.OptionsOf("--history-size=3"), files));
        Assert.AreEqual(0, files.Writes);
    }

    [TestMethod]
    public void Open_SeveralHistories_CreatesEachAndUsesTheLast()
    {
        FzfHistory? history = FzfHistory.Open(FinderRun.OptionsOf("--history=a", "--history=b"), files);

        history!.Add("x");

        Assert.AreEqual(string.Empty, files["a"]);
        Assert.AreEqual("x\n", files["b"]);
        Assert.AreEqual(1000, history.Maximum);
    }

    [TestMethod]
    public void Open_NoHistoryAfterHistory_CreatesTheFileButIsOff()
    {
        Assert.IsNull(FzfHistory.Open(FinderRun.OptionsOf("--history=a", "--no-history"), files));
        Assert.IsTrue(files.Has("a"));
    }

    [TestMethod]
    [DataRow("--history=h", "--history-size=2")]
    [DataRow("--history-size=2", "--history=h")]
    public void Open_AHistorySizeOnEitherSide_IsTheMaximum(string first, string second) =>
        Assert.AreEqual(2, FzfHistory.Open(FinderRun.OptionsOf(first, second), files)!.Maximum);

    private FzfHistory OpenAt(int maximum) => FzfHistory.Open("h", maximum, files);
}
