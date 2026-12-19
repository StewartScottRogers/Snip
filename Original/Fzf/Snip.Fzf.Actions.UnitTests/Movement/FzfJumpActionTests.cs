using System.Text;

namespace Snip.Fzf.Actions.Movement;

/// <summary><c>jump</c> and <c>jump-accept</c>, and the key typed after them, over <c>seq 20</c> on eight list lines, measured with fzf 0.76.0 (see <see cref="MovementHarness"/>).</summary>
[TestClass]
public sealed class FzfJumpActionTests
{
    [TestMethod]
    [DataRow("jump", FzfJumpMode.Enabled)]
    [DataRow("jump-accept", FzfJumpMode.AcceptEnabled)]
    public async Task Jump_TurnsOnJumpMode(string action, FzfJumpMode mode)
    {
        MovementHarness finder = await new MovementHarness().RunAsync(action);

        Assert.AreEqual(mode, finder.Jump.Mode);
    }

    [TestMethod]
    public async Task Land_OnTheSecondLabel_MovesToTheSecondVisibleEntry()
    {
        MovementHarness finder = await new MovementHarness().RunAsync("jump");

        FzfJumpLanding landing = Land(finder, 's');

        Assert.AreEqual(FzfJumpLanding.Jumped, landing);
        Assert.AreEqual("2", finder.CursorItem);
        Assert.AreEqual(FzfJumpMode.Disabled, finder.Jump.Mode);
    }

    [TestMethod]
    public async Task Land_AfterNineUp_CountsLabelsFromTheScrollOffset()
    {
        MovementHarness finder = await (await new MovementHarness().RepeatAsync("up", 9)).RunAsync("jump");

        Land(finder, 's');

        Assert.AreEqual("7", finder.CursorItem);
    }

    [TestMethod]
    public async Task Land_OnACharacterThatIsNoLabel_CancelsAndStays()
    {
        MovementHarness finder = await new MovementHarness().RunAsync("up", "up", "jump");

        FzfJumpLanding landing = Land(finder, '1');

        Assert.AreEqual(FzfJumpLanding.Cancelled, landing);
        Assert.AreEqual("3", finder.CursorItem);
        Assert.AreEqual(FzfJumpMode.Disabled, finder.Jump.Mode);
    }

    [TestMethod]
    public async Task Land_OnAKeyThatTypesNothing_Cancels()
    {
        MovementHarness finder = await new MovementHarness().RunAsync("jump");

        Assert.AreEqual(FzfJumpLanding.Cancelled, finder.Jump.Land(null, finder.Settings, finder.Selection, finder.Viewport));
    }

    [TestMethod]
    public async Task Land_OnALabelPastTheList_Cancels()
    {
        MovementHarness finder = await new MovementHarness(count: 3).RunAsync("jump-accept");

        Assert.AreEqual(FzfJumpLanding.Cancelled, Land(finder, 'k'));
        Assert.AreEqual("1", finder.CursorItem);
    }

    [TestMethod]
    public async Task Land_OnALabelPastTheWindow_Cancels()
    {
        MovementHarness finder = await new MovementHarness(maxItems: 2).RunAsync("jump");

        Assert.AreEqual(FzfJumpLanding.Cancelled, Land(finder, 'd'));
    }

    [TestMethod]
    public async Task Land_AfterJumpAcceptWithJumpLabels_MovesAndAccepts()
    {
        MovementHarness finder = await new MovementHarness(settings: new() { JumpLabels = "xyz" }).RunAsync("jump-accept");

        FzfJumpLanding landing = Land(finder, 'z');

        Assert.AreEqual(FzfJumpLanding.JumpedToAccept, landing);
        Assert.AreEqual("3", finder.CursorItem);
    }

    [TestMethod]
    public async Task Land_OnAnEmptyList_Cancels()
    {
        MovementHarness finder = await new MovementHarness(count: 0).RunAsync("jump");

        Assert.AreEqual(FzfJumpLanding.Cancelled, Land(finder, 'a'));
        Assert.AreEqual(0, finder.Selection.Cursor);
    }

    [TestMethod]
    public void Land_RefusesMissingServices()
    {
        MovementHarness finder = new();
        FzfJumpState jump = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => jump.Land(null, null!, finder.Selection, finder.Viewport));
        Assert.ThrowsExactly<ArgumentNullException>(() => jump.Land(null, finder.Settings, null!, finder.Viewport));
        Assert.ThrowsExactly<ArgumentNullException>(() => jump.Land(null, finder.Settings, finder.Selection, null!));
    }

    [TestMethod]
    public async Task Jump_WithoutAContext_Throws()
    {
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await new FzfJumpAction().ExecuteAsync(null!, new("jump", null, default), CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await new FzfJumpAcceptAction().ExecuteAsync(null!, new("jump-accept", null, default), CancellationToken.None));
    }

    private static FzfJumpLanding Land(MovementHarness finder, char typed) =>
        finder.Jump.Land(new Rune(typed), finder.Settings, finder.Selection, finder.Viewport);
}
