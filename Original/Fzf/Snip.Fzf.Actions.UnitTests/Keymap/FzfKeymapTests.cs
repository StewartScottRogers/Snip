using Snip.Fzf.Options.Typed.Binding;
using static Snip.Fzf.Actions.Keymap.KeymapFixture;

namespace Snip.Fzf.Actions.Keymap;

/// <summary>
/// <c>--bind</c> and <c>--expect</c> over the default keymap, and the keymap operations behind <c>unbind</c>,
/// <c>rebind</c> and <c>toggle-bind</c>. Measured on the pinned fzf 0.76.0 (Linux, WSL, under <c>script</c>, input
/// <c>a</c>, <c>b</c>, <c>c</c>, 2026-12-18): <c>--bind ctrl-k:down</c> then <c>ctrl-k</c> Enter prints <c>a</c>;
/// <c>--bind ctrl-k:+accept</c> then <c>ctrl-k</c> prints <c>a</c> (a leading <c>+</c> does not append to a
/// default); <c>--bind ctrl-k:</c> leaves <c>ctrl-k</c> doing nothing; <c>--bind ctrl-x:up --bind ctrl-x:+accept</c>
/// prints <c>b</c>; <c>--bind ctrl-x:up+up --bind ctrl-x:accept</c> prints <c>a</c>; <c>start:unbind(ctrl-k)</c>
/// leaves <c>ctrl-k</c> doing nothing, and <c>ctrl-x:rebind(ctrl-k)</c> and <c>ctrl-x:toggle-bind(ctrl-k)</c> give it
/// <c>up</c> back.
/// </summary>
[TestClass]
public sealed class FzfKeymapTests
{
    [TestMethod]
    public void Bind_OverridesADefault() =>
        Assert.AreEqual("down", Names(Build("--bind", "ctrl-k:down"), "ctrl-k"));

    [TestMethod]
    public void Bind_WithALeadingPlus_ReplacesTheDefaultRatherThanAppending() =>
        Assert.AreEqual("accept", Names(Build("--bind", "ctrl-k:+accept"), "ctrl-k"));

    [TestMethod]
    public void Bind_WithNoActions_LeavesTheKeyBoundToNothing()
    {
        FzfKeymap keymap = Build("--bind", "ctrl-k:");

        Assert.IsTrue(keymap.IsBound(Key("ctrl-k")));
        Assert.IsEmpty(keymap.ActionsFor(Key("ctrl-k")));
    }

    [TestMethod]
    public void Bind_PlusChain_KeepsItsOrder_AndALaterPlusAppendsToAnEarlierBind()
    {
        Assert.AreEqual("up+up+accept", Names(Build("--bind", "ctrl-x:up+up+accept"), "ctrl-x"));
        Assert.AreEqual("up+accept", Names(Build("--bind", "ctrl-x:up", "--bind", "ctrl-x:+accept"), "ctrl-x"));
        Assert.AreEqual("accept", Names(Build("--bind", "ctrl-x:up+up", "--bind", "ctrl-x:accept"), "ctrl-x"));
    }

    [TestMethod]
    public void Bind_MovesPreviewWindowActionsFirst_KeepingTheirOrder() =>
        Assert.AreEqual(
            "change-preview-window(up)+toggle-preview+preview(cat {})+up",
            Names(Build("--bind", "ctrl-x:change-preview-window(up)+preview(cat {})+toggle-preview+up"), "ctrl-x"));

    [TestMethod]
    public void Bind_OfEnter_AlsoBindsAnUnboundDoubleClick() =>
        Assert.AreEqual("up+accept", Names(Build("--bind", "enter:up+accept"), "double-click"));

    [TestMethod]
    public void Bind_OfDoubleClick_IsKept() =>
        Assert.AreEqual("toggle", Names(Build("--bind", "double-click:toggle"), "double-click"));

    [TestMethod]
    public void Bind_OfAnEventAndATimer_AreTriggers()
    {
        FzfKeymap keymap = Build("--bind", "start:first", "--bind", "every(0.2):refresh-preview");

        Assert.AreEqual("first", Names(keymap.ActionsFor(FzfTriggerEvents.Start)));
        CollectionAssert.AreEqual(new[] { TimeSpan.FromMilliseconds(200) }, keymap.TimerIntervals.ToArray());
    }

    [TestMethod]
    public void History_BindsCtrlPAndCtrlN_UnlessBindBindsThem()
    {
        FzfKeymapSettings history = Unix with { HasHistory = true };
        FzfKeymap keymap = FzfKeymap.Build(Bindings("--bind", "ctrl-n:down"), history);

        Assert.AreEqual("prev-history", Names(keymap, "ctrl-p"));
        Assert.AreEqual("down", Names(keymap, "ctrl-n"));
    }

    [TestMethod]
    public void Resize_WhenTheRendererRaisesIt_ClearsTheScreenFirst()
    {
        FzfKeymapSettings resizing = Unix with { EmitsResizeEvents = true };

        Assert.AreEqual("clear-screen", Names(FzfKeymap.Build(Bindings(), resizing).ActionsFor(FzfTriggerEvents.Resize)));
        Assert.AreEqual("clear-screen+first", Names(FzfKeymap.Build(Bindings("--bind", "resize:first"), resizing).ActionsFor(FzfTriggerEvents.Resize)));
        Assert.IsFalse(Build().IsBound(FzfTriggerEvents.Resize));
    }

    [TestMethod]
    public void Rebind_RestoresTheStartingActions_WhichDoNotHoldTheResizeClear()
    {
        FzfKeymap keymap = FzfKeymap.Build(Bindings("--bind", "resize:first"), Unix with { EmitsResizeEvents = true });

        keymap.Unbind([FzfTriggerEvents.Resize]);
        keymap.Rebind([FzfTriggerEvents.Resize]);

        Assert.AreEqual("first", Names(keymap.ActionsFor(FzfTriggerEvents.Resize)));
    }

    [TestMethod]
    public void Expect_GivesItsKeysInOrder_AndLeavesTheirBindings()
    {
        FzfKeymap keymap = Build("--expect=ctrl-x,ctrl-k", "--bind", "ctrl-x:up");

        CollectionAssert.AreEqual(new[] { Key("ctrl-x"), Key("ctrl-k") }, keymap.Expect.ToArray());
        Assert.IsTrue(keymap.IsExpected(Key("ctrl-k")));
        Assert.IsFalse(keymap.IsExpected(Key("enter")));
        Assert.AreEqual("up", Names(keymap, "ctrl-x"));
    }

    [TestMethod]
    public void Unbind_OfADefault_LeavesTheKeyUnbound_AndRebindRestoresIt()
    {
        FzfKeymap keymap = Build();

        keymap.Unbind([Key("ctrl-k")]);
        Assert.IsFalse(keymap.IsBound(Key("ctrl-k")));
        Assert.IsEmpty(keymap.ActionsFor(Key("ctrl-k")));

        keymap.Rebind([Key("ctrl-k")]);
        Assert.AreEqual("up", Names(keymap, "ctrl-k"));
    }

    [TestMethod]
    public void Rebind_OfAKeyNeverBound_LeavesItUnbound()
    {
        FzfKeymap keymap = Build();

        keymap.Rebind([Key("ctrl-o")]);

        Assert.IsFalse(keymap.IsBound(Key("ctrl-o")));
    }

    [TestMethod]
    public void ToggleBind_UnbindsABoundKey_ThenRestoresIt_AndIgnoresAKeyNeverBound()
    {
        FzfKeymap keymap = Build();

        keymap.ToggleBind([Key("ctrl-k"), Key("ctrl-o")]);
        Assert.IsFalse(keymap.IsBound(Key("ctrl-k")));
        Assert.IsFalse(keymap.IsBound(Key("ctrl-o")));

        keymap.ToggleBind([Key("ctrl-k")]);
        Assert.AreEqual("up", Names(keymap, "ctrl-k"));
    }

    [TestMethod]
    public void Operations_RefuseNoTriggers()
    {
        FzfKeymap keymap = Build();

        Assert.ThrowsExactly<ArgumentNullException>(() => keymap.Unbind(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => keymap.Rebind(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => keymap.ToggleBind(null!));
    }

    [TestMethod]
    public void Build_RefusesNoBindingsOrSettings()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfKeymap.Build(null!, Unix));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfKeymap.Build(new FzfBindings([], []), null!));
    }
}
