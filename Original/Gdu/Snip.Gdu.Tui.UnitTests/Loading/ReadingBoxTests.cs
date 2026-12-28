using Snip.Gdu.Tui.Input;

namespace Snip.Gdu.Tui.Loading;

[TestClass]
public sealed class ReadingBoxTests
{
    [TestMethod]
    public void Open_UntilTheExportIsRead_ShowsGdusReadingBox()
    {
        SessionDriver driver = new();
        ReadingBox.Open(driver.Session, () => new TreeLoadResult(FixtureTree.Scan("/work/t"), null));

        string[] rows = driver.Rows(60, 24);
        string[] afterKeys = driver.Type("?dsj").Press(KeyKind.Tab, KeyKind.Escape, KeyKind.Enter).Rows(60, 24);

        Assert.AreSequenceEqual(
            [
                " ┌───────────────────── Reading... ──────────────────────┐",
                " │                                                       │",
                " │                                                       │",
                " │  Reading analysis from file...                        │",
                " │                                                       │",
                " │                                                       │",
                " │                                                       │",
                " └───────────────────────────────────────────────────────┘",
            ],
            rows[10..18]);
        Assert.AreSequenceEqual(rows, afterKeys);

        string read = driver.FinishWork().All();
        Assert.DoesNotContain("Reading", read);
        Assert.Contains("big.bin", read);
    }

    [TestMethod]
    public void Open_ExportThatCannotBeRead_ShowsWhy()
    {
        SessionDriver driver = new();
        ReadingBox.Open(driver.Session, () => new TreeLoadResult(null, "Error reading file: nonsense"));

        Assert.Contains("Error reading file: nonsense", driver.FinishWork().All());
    }

    [TestMethod]
    [DataRow('q')]
    [DataRow('Q')]
    public void Press_Q_QuitsWhileItReads(char key)
    {
        SessionDriver driver = new();
        ReadingBox.Open(driver.Session, () => new TreeLoadResult(null, "unread"));

        Assert.IsNotNull(driver.Type($"{key}").Session.Outcome);
    }

    [TestMethod]
    public void Press_CtrlC_EndsTheUiWhileItReads()
    {
        SessionDriver driver = new();
        ReadingBox.Open(driver.Session, () => new TreeLoadResult(null, "unread"));

        Assert.IsNotNull(driver.Press(KeyKind.Interrupt).Session.Outcome);
    }
}
