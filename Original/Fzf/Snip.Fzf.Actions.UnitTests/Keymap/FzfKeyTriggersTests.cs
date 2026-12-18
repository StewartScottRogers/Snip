using System.Text;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Actions.Keymap;

/// <summary>A decoded key press gives the trigger Snip.Fzf.Options spells for the same key in <c>--bind</c>.</summary>
[TestClass]
public sealed class FzfKeyTriggersTests
{
    private const FzfKeyModifiers None = FzfKeyModifiers.None;
    private const FzfKeyModifiers Ctrl = FzfKeyModifiers.Ctrl;
    private const FzfKeyModifiers Alt = FzfKeyModifiers.Alt;
    private const FzfKeyModifiers Shift = FzfKeyModifiers.Shift;

    private static string Spell(FzfKey key, FzfKeyModifiers modifiers, char? character = null, bool isWindows = false) =>
        FzfKeyTriggers.For(new FzfKeyEvent(key, modifiers, character is null ? null : new Rune(character.Value), []), isWindows).Name;

    [TestMethod]
    [DataRow('a', None, "a")]
    [DataRow('A', None, "A")]
    [DataRow(' ', None, "space")]
    [DataRow('a', Ctrl, "ctrl-a")]
    [DataRow('A', Ctrl, "ctrl-a")]
    [DataRow('i', Ctrl, "tab")]
    [DataRow('m', Ctrl, "enter")]
    [DataRow('h', Ctrl, "ctrl-backspace")]
    [DataRow('6', Ctrl, "ctrl-^")]
    [DataRow('_', Ctrl, "ctrl-/")]
    [DataRow(']', Ctrl, "ctrl-]")]
    [DataRow('x', Alt, "alt-x")]
    [DataRow('J', Alt, "alt-J")]
    [DataRow(' ', Alt, "alt-space")]
    [DataRow('a', Ctrl | Alt, "ctrl-alt-a")]
    [DataRow('h', Ctrl | Alt, "ctrl-alt-backspace")]
    [DataRow('m', Ctrl | Alt, "ctrl-alt-m")]
    public void For_CharacterKey(char character, FzfKeyModifiers modifiers, string expected) =>
        Assert.AreEqual(expected, Spell(FzfKey.Character, modifiers, character));

    [TestMethod]
    public void For_CtrlH_OnWindows_IsAKeyOfItsOwn()
    {
        Assert.AreEqual("ctrl-h", Spell(FzfKey.Character, Ctrl, 'h', isWindows: true));
        Assert.AreEqual("ctrl-alt-h", Spell(FzfKey.Character, Ctrl | Alt, 'h', isWindows: true));
    }

    [TestMethod]
    [DataRow(FzfKey.Space, None, "space")]
    [DataRow(FzfKey.Space, Ctrl, "ctrl-space")]
    [DataRow(FzfKey.Space, Alt, "alt-space")]
    [DataRow(FzfKey.Enter, None, "enter")]
    [DataRow(FzfKey.Enter, Alt, "ctrl-alt-m")]
    [DataRow(FzfKey.Tab, None, "tab")]
    [DataRow(FzfKey.Tab, Shift, "shift-tab")]
    [DataRow(FzfKey.Backspace, None, "backspace")]
    [DataRow(FzfKey.Backspace, Ctrl, "ctrl-backspace")]
    [DataRow(FzfKey.Backspace, Alt, "alt-backspace")]
    [DataRow(FzfKey.Backspace, Ctrl | Alt, "ctrl-alt-backspace")]
    [DataRow(FzfKey.Escape, None, "esc")]
    [DataRow(FzfKey.Insert, None, "insert")]
    [DataRow(FzfKey.F1, None, "f1")]
    [DataRow(FzfKey.F12, None, "f12")]
    [DataRow(FzfKey.Up, None, "up")]
    [DataRow(FzfKey.Up, Alt, "alt-up")]
    [DataRow(FzfKey.Down, Shift, "shift-down")]
    [DataRow(FzfKey.Left, Ctrl, "ctrl-left")]
    [DataRow(FzfKey.Right, Alt | Shift, "alt-shift-right")]
    [DataRow(FzfKey.Home, Ctrl | Alt, "ctrl-alt-home")]
    [DataRow(FzfKey.End, Ctrl | Shift, "ctrl-shift-end")]
    [DataRow(FzfKey.Delete, Ctrl | Alt | Shift, "ctrl-alt-shift-delete")]
    [DataRow(FzfKey.PageUp, None, "page-up")]
    [DataRow(FzfKey.PageDown, Alt, "alt-page-down")]
    public void For_NamedKey(FzfKey key, FzfKeyModifiers modifiers, string expected) =>
        Assert.AreEqual(expected, Spell(key, modifiers));

    [TestMethod]
    public void For_EveryFzfKey_HasASpelling()
    {
        foreach (FzfKey key in Enum.GetValues<FzfKey>())
        {
            Assert.IsGreaterThan(0, Spell(key, None, key == FzfKey.Character ? 'q' : null).Length);
        }
    }

    [TestMethod]
    public void For_MatchesTheTriggerOfTheSameKeyInBind()
    {
        FzfBindingTrigger bound = KeymapFixture.Bindings("--bind", "alt-enter:abort").Bindings[0].Trigger;

        Assert.AreEqual(bound, FzfKeyTriggers.For(new FzfKeyEvent(FzfKey.Enter, Alt, null, []), isWindows: false));
    }

    [TestMethod]
    public void For_RefusesNoKey() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfKeyTriggers.For(null!, isWindows: false));

    [TestMethod]
    [DataRow("a", "a")]
    [DataRow("A", "A")]
    [DataRow(",", ",")]
    [DataRow("space", " ")]
    [DataRow("ctrl-a", null)]
    [DataRow("enter", null)]
    public void TypedCharacter_OfAKey(string name, string? expected) =>
        Assert.AreEqual(expected, FzfKeyTriggers.TypedCharacter(FzfBindingTrigger.Key(name)));

    [TestMethod]
    public void TypedCharacter_OfAnEventOrTimer_IsNone()
    {
        Assert.IsNull(FzfKeyTriggers.TypedCharacter(FzfBindingTrigger.Event("one")));
        Assert.IsNull(FzfKeyTriggers.TypedCharacter(FzfBindingTrigger.Every(TimeSpan.FromSeconds(1))));
    }
}
