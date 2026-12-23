using Snip.Gdu.Tui.Actions.Viewing.Compressed;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Listing;

namespace Snip.Gdu.Tui.Actions.Viewing;

/// <summary>The viewer through the UI, with the largest file of the fixture selected.</summary>
[TestClass]
public sealed class FileViewPageTests
{
    private const string BigFile = "/work/t/big.bin";

    private readonly FakeViewedFiles files = new();
    private readonly SessionDriver driver = SessionDriver.Showing(null, "/work/t");

    [TestMethod]
    public void Open_AFile_ShowsItInThePlaceOfTheListing()
    {
        string[] rows = View("one\ntwo\n").Rows(60, 7);

        Assert.StartsWith(" gdu ~ Use arrow keys", rows[0]);
        Assert.AreEqual(" --- /work/t/big.bin ---", rows[1]);
        CollectionAssert.AreEqual((string[])["one", "two", "", ""], rows[2..6]);
        Assert.StartsWith(" Total disk usage:", rows[6]);
    }

    [TestMethod]
    public void Open_UntilItIsRead_KeepsTheListing()
    {
        files.Add(BigFile, "one\n");

        new ViewFileAction(files).Run(driver.Session);

        Assert.AreEqual(" --- /work/t ---", driver.Rows()[1]);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Press_QOrEscape_LeavesAndClosesTheFile(bool isEscape)
    {
        View("one\n");

        driver.Session.Press(isEscape ? new KeyPress(KeyKind.Escape) : KeyPress.Typed('q'));
        driver.FinishWork();

        Assert.AreEqual(" --- /work/t ---", driver.Rows()[1]);
        Assert.IsNull(driver.Session.Outcome);
        Assert.IsTrue(files.Opened[0].IsClosed);
    }

    [TestMethod]
    public void Press_CtrlC_EndsTheUiWithoutAWordAndClosesTheFile()
    {
        View("one\n");

        driver.Press(KeyKind.Interrupt).FinishWork();

        Assert.IsNotNull(driver.Session.Outcome);
        Assert.IsFalse(driver.Session.Outcome.ClearsProgressIndicator);
        Assert.IsTrue(files.Opened[0].IsClosed);
    }

    [TestMethod]
    public void Press_OtherKeys_DoNothing()
    {
        View("one\ntwo\n");

        string before = driver.All();
        driver.Type("?dsx").Press(KeyKind.Enter, KeyKind.Tab).FinishWork();

        Assert.AreEqual(before, driver.All());
    }

    [TestMethod]
    public void Press_G_ReadsOnOnlyNearTheEndOfWhatWasRead()
    {
        View(Lines(3000));

        Assert.AreEqual("line 496", TypeAndShow("G"));
        Assert.AreEqual("line 997", TypeAndShow("G"));
        Assert.AreEqual("line 997", PressAndShow(KeyKind.End));
        Assert.AreEqual("line 996", TypeAndShow("k"));
        Assert.AreEqual("line 1", PressAndShow(KeyKind.Home));
        Assert.AreEqual("line 2", TypeAndShow("j"));
        Assert.AreEqual("line 9", PressAndShow(KeyKind.PageDown));
        Assert.AreEqual("line 3", PressAndShow(KeyKind.PageDown, KeyKind.PageUp, KeyKind.PageUp, KeyKind.Down));
    }

    [TestMethod]
    public void Press_KeysWhileItIsRead_WaitForIt()
    {
        files.Add(BigFile, Lines(3000));
        new ViewFileAction(files).Run(driver.Session);

        driver.Press(KeyKind.PageDown).Type("j");
        driver.Rows();
        driver.FinishWork();
        Assert.AreEqual("line 9", driver.Rows()[2]);

        driver.Type("GGGj");
        driver.FinishWork().FinishWork().FinishWork();
        Assert.AreEqual("line 1999", driver.Rows()[2]);
    }

    [TestMethod]
    public void Press_KeysBeforeTheFirstFrame_WaitForIt()
    {
        files.Add(BigFile, Lines(3000));
        new ViewFileAction(files).Run(driver.Session);
        driver.Press(KeyKind.PageDown);

        driver.FinishWork();
        driver.Rows();
        driver.FinishWork();

        Assert.AreEqual("line 8", driver.Rows()[2]);
    }

    [TestMethod]
    public void Press_LeavingBeforeTheFirstFrame_ForgetsTheWaitingKeys()
    {
        files.Add(BigFile, Lines(3000));
        new ViewFileAction(files).Run(driver.Session);
        driver.Type("G").FinishWork();

        driver.Type("q").FinishWork();

        Assert.AreEqual(" --- /work/t ---", driver.Rows()[1]);
        Assert.HasCount(1, files.Opened);
    }

    [TestMethod]
    public void Press_QWhileItIsOpened_LeavesAtOnce()
    {
        files.Add(BigFile, "one\n");
        new ViewFileAction(files).Run(driver.Session);

        driver.Type("q").FinishWork();

        Assert.AreEqual(" --- /work/t ---", driver.Rows()[1]);
        Assert.IsTrue(files.Opened[0].IsClosed);
    }

    [TestMethod]
    public void Open_Refused_SaysWhyAndGivesTheKeysToTheListing()
    {
        new ViewFileAction(files).Run(driver.Session);
        driver.Type("s").FinishWork();

        string shown = driver.All();

        Assert.Contains("Error opening file: stat", shown);
        Assert.Contains("Sorting by: size asc", shown);
        Assert.DoesNotContain("Error", driver.Press(KeyKind.Enter).All());
    }

    [TestMethod]
    public void Open_Refused_StopsGivingKeysOnceTheUiHasEnded()
    {
        new ViewFileAction(files).Run(driver.Session);

        driver.Type("Qs").FinishWork();

        Assert.IsNotNull(driver.Session.Outcome);
        Assert.AreEqual(Snip.Gdu.Analysis.DiskSortOrder.Descending, driver.Session.Browser.SortOrder);
    }

    [TestMethod]
    public void Open_NoRegularFile_SaysSoInTheHeader()
    {
        files.AddOpening(BigFile, () => ViewedFileOpening.NotRegular);
        new ViewFileAction(files).Run(driver.Session);

        string[] rows = driver.FinishWork().Rows();

        Assert.AreEqual(" Only regular files can be viewed", rows[0]);
        Assert.AreEqual(" --- /work/t ---", rows[1]);
    }

    [TestMethod]
    public void Open_DamagedInItsFirstPart_ShowsTheTextAndTheErrorOnLeaving()
    {
        byte[] whole = CompressedSamples.Gzip("one\ntwo\n");
        files.Add(BigFile, whole[..^3]);
        new ViewFileAction(files).Run(driver.Session);
        driver.FinishWork();

        string viewed = driver.All();
        string left = driver.Type("q").All();

        Assert.Contains("one\ntwo\n", viewed);
        Assert.DoesNotContain("Error", viewed);
        Assert.Contains("unexpected EOF", left);
        Assert.Contains(" --- /work/t ---", left);
    }

    [TestMethod]
    public void Press_ReachingADamagedPart_ShowsTheErrorOverTheText()
    {
        files.AddFailing(BigFile, System.Text.Encoding.ASCII.GetBytes(Lines(510)), new IOException("bad disk"));
        new ViewFileAction(files).Run(driver.Session);
        driver.FinishWork().Rows();

        driver.Type("G");
        driver.Rows();
        driver.Type("G").FinishWork();
        string failed = driver.All(90, 20);
        string stillFailed = driver.Type("qk").All(90, 20);
        string closed = driver.Press(KeyKind.Enter).All(90, 20);

        Assert.Contains("bad disk", failed);
        Assert.AreEqual(failed, stillFailed);
        Assert.DoesNotContain("bad disk", closed);
        Assert.Contains("line 510", closed);
        Assert.DoesNotContain("Error", driver.Type("q").All());
    }

    [TestMethod]
    public void Draw_EscapeSequences_NeverReachTheTerminal()
    {
        View("\e[31mred\e]0;title\a\n\u009B31mc1\nbidi\u202Etxt\n");
        Screen.ScreenWriter writer = new(Screen.ColourDepth.None);

        string written = writer.Render(driver.Session.Draw(40, 9));

        Assert.Contains("[31mred]0;title", written);
        Assert.DoesNotContain("\e[31m", written);
        Assert.DoesNotContain("\e]", written);
        Assert.IsFalse(written.AsSpan().ContainsAny("\a\u009B\u202E"));
    }

    [TestMethod]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    public void Draw_ATinyTerminal_DoesNotFail(int height)
    {
        View("one\ntwo\n");

        Assert.HasCount(height, driver.Rows(1, height));
    }

    [TestMethod]
    public void Press_GoingBackInAVeryLongFile_ReadsItAgain()
    {
        files.Add(BigFile, Lines(3000));
        new FileViewPage(driver.Session, files, BigFile, mostHeld: 1000).Open();
        driver.FinishWork().Rows();
        driver.Type("G").FinishWork().Type("G").FinishWork().Rows();
        // Three quarters of what may be held are nine lines of the first part.
        while (driver.Rows()[2] != "line 493")
        {
            driver.Press(KeyKind.Up);
        }

        Assert.StartsWith(" gdu ~", driver.Type("x").Rows()[0]);
        Assert.AreEqual(" The lines above are no longer held: press g to read the file again", driver.Press(KeyKind.Up).Rows()[0]);
        Assert.AreEqual("line 493", driver.Press(KeyKind.PageUp).Rows()[2]);

        Assert.AreEqual("line 1", driver.Press(KeyKind.Home).FinishWork().Rows()[2]);
        Assert.HasCount(2, files.Opened);
        Assert.IsTrue(files.Opened[0].IsClosed);
        Assert.IsFalse(files.Opened[1].IsClosed);
    }

    private SessionDriver View(string content)
    {
        files.Add(BigFile, content);
        new ViewFileAction(files).Run(driver.Session);
        driver.Rows();
        return driver.FinishWork();
    }

    private static string Lines(int count) => string.Concat(Enumerable.Range(1, count).Select(number => $"line {number}\n"));

    private string TypeAndShow(string keys)
    {
        driver.Rows();
        return driver.Type(keys).FinishWork().Rows()[2];
    }

    private string PressAndShow(params KeyKind[] keys)
    {
        driver.Rows();
        return driver.Press(keys).FinishWork().Rows()[2];
    }
}
