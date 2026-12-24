using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Actions.Launching;
using Snip.Gdu.Tui.Actions.Viewing;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Loading;

namespace Snip.Gdu.Tui.Actions;

/// <summary>The keys that open or start something, in a browsed archive.</summary>
[TestClass]
public sealed class ArchiveKeysTests : IDisposable
{
    private readonly TemporaryArchiveTree tree = new();

    public void Dispose() => tree.Dispose();

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void SpawnShell_InAnArchive_IsRefusedBeforeItSaysThatItIsTurnedOff(bool isDisabled)
    {
        LaunchingSession session = InTheArchive(new GduTuiOptions { LaunchingIsDisabled = isDisabled }).Run(new SpawnShellAction());

        Assert.Contains("Spawning shell is not supported in archives", session.Shown());
        Assert.IsEmpty(session.Started);
        Assert.IsEmpty(session.Fake.WorkingDirectories);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ViewFile_InAnArchive_IsRefusedBeforeItSaysThatItIsTurnedOff(bool isDisabled)
    {
        LaunchingSession session = InTheArchive(new GduTuiOptions { ViewingIsDisabled = isDisabled }).Run(new ViewFileAction(new FakeViewedFiles()));

        Assert.Contains("Viewing content is not supported in archives", session.Shown());
    }

    /// <summary>gdu gives the opener the path, where something else may be by now. Snip differs on purpose (ADR-0346).</summary>
    [TestMethod]
    public void OpenItem_InAnArchive_StartsNothing()
    {
        LaunchingSession session = InTheArchive(new GduTuiOptions());
        tree.ReplaceArchiveWithADirectory();
        int items = session.Session.Browser.Rows.Count - 1;

        for (int item = 0; item < items; item++)
        {
            session.Press(new KeyPress(KeyKind.Down)).Run(new OpenItemAction("opener"));
            Assert.Contains("it is inside an archive", session.Shown());
            session.Press(new KeyPress(KeyKind.Enter));
        }

        Assert.IsEmpty(session.Started);
    }

    [TestMethod]
    public void OpenItem_OnTheArchive_OpensTheFile()
    {
        LaunchingSession session = InTheArchive(new GduTuiOptions()).Press(new KeyPress(KeyKind.Left)).Run(new OpenItemAction("opener"));

        Assert.AreSequenceEqual([tree.Archive], Assert.ContainsSingle(session.Started).Request.Arguments);
    }

    private LaunchingSession InTheArchive(GduTuiOptions options)
    {
        LaunchingSession session = new(OperatingSystem.IsWindows(), options);
        session.Session.List(new TreeLoadResult(tree.Scan(), null));
        while (session.Session.Browser.SelectedItem?.Name != "a.zip")
        {
            session.Press(new KeyPress(KeyKind.Down));
        }

        return session.Press(new KeyPress(KeyKind.Enter));
    }
}
