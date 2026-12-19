namespace Snip.Fzf.Options;

[TestClass]
public sealed class FzfKeyNamesTests
{
    /// <summary>Every key and event name fzf 0.76.0's --man lists, with its patterns filled in; the pinned fzf accepts each one.</summary>
    private static readonly string[] DocumentedKeys =
    [
        "alt-/",
        "alt-a",
        "alt-backspace",
        "alt-bs",
        "alt-bspace",
        "alt-delete",
        "alt-down",
        "alt-end",
        "alt-enter",
        "alt-home",
        "alt-left",
        "alt-page-down",
        "alt-page-up",
        "alt-right",
        "alt-shift-delete",
        "alt-shift-down",
        "alt-shift-end",
        "alt-shift-home",
        "alt-shift-left",
        "alt-shift-page-down",
        "alt-shift-page-up",
        "alt-shift-right",
        "alt-shift-up",
        "alt-space",
        "alt-up",
        "backspace",
        "backward-eof",
        "bs",
        "bspace",
        "btab",
        "change",
        "click-footer",
        "click-header",
        "ctrl-/",
        "ctrl-6",
        "ctrl-]",
        "ctrl-^",
        "ctrl-_",
        "ctrl-a",
        "ctrl-alt-a",
        "ctrl-alt-backspace",
        "ctrl-alt-bs",
        "ctrl-alt-bspace",
        "ctrl-alt-delete",
        "ctrl-alt-down",
        "ctrl-alt-end",
        "ctrl-alt-h",
        "ctrl-alt-home",
        "ctrl-alt-left",
        "ctrl-alt-m",
        "ctrl-alt-page-down",
        "ctrl-alt-page-up",
        "ctrl-alt-right",
        "ctrl-alt-shift-delete",
        "ctrl-alt-shift-down",
        "ctrl-alt-shift-end",
        "ctrl-alt-shift-home",
        "ctrl-alt-shift-left",
        "ctrl-alt-shift-page-down",
        "ctrl-alt-shift-page-up",
        "ctrl-alt-shift-right",
        "ctrl-alt-shift-up",
        "ctrl-alt-up",
        "ctrl-alt-z",
        "ctrl-backspace",
        "ctrl-bs",
        "ctrl-bspace",
        "ctrl-delete",
        "ctrl-down",
        "ctrl-end",
        "ctrl-home",
        "ctrl-left",
        "ctrl-m",
        "ctrl-page-down",
        "ctrl-page-up",
        "ctrl-right",
        "ctrl-shift-delete",
        "ctrl-shift-down",
        "ctrl-shift-end",
        "ctrl-shift-home",
        "ctrl-shift-left",
        "ctrl-shift-page-down",
        "ctrl-shift-page-up",
        "ctrl-shift-right",
        "ctrl-shift-up",
        "ctrl-space",
        "ctrl-up",
        "ctrl-z",
        "del",
        "delete",
        "double-click",
        "down",
        "end",
        "enter",
        "esc",
        "every(1)",
        "f1",
        "f10",
        "f11",
        "f12",
        "f2",
        "f3",
        "f4",
        "f5",
        "f6",
        "f7",
        "f8",
        "f9",
        "focus",
        "home",
        "insert",
        "jump",
        "jump-cancel",
        "left",
        "left-click",
        "load",
        "multi",
        "one",
        "page-down",
        "page-up",
        "pgdn",
        "pgup",
        "preview-scroll-down",
        "preview-scroll-up",
        "resize",
        "result",
        "result-final",
        "return",
        "right",
        "right-click",
        "scroll-down",
        "scroll-up",
        "shift-delete",
        "shift-down",
        "shift-end",
        "shift-home",
        "shift-left",
        "shift-left-click",
        "shift-page-down",
        "shift-page-up",
        "shift-right",
        "shift-right-click",
        "shift-scroll-down",
        "shift-scroll-up",
        "shift-tab",
        "shift-up",
        "space",
        "start",
        "tab",
        "up",
        "zero",
    ];

    [TestMethod]
    public void ParseKeyChords_EveryDocumentedKey_IsAccepted()
    {
        IReadOnlyList<string> keys = FzfKeyNames.ParseKeyChords(string.Join(',', DocumentedKeys), "key names required");

        CollectionAssert.AreEqual(DocumentedKeys, keys.ToArray());
    }

    [TestMethod]
    [DataRow("a,,b", new[] { "a", "b" })]
    [DataRow(",", new[] { "," })]
    [DataRow(",,a", new[] { "a", "," })]
    [DataRow("alt-,,x", new[] { "alt-,", "x" })]
    [DataRow("ALT-中,F1,Ctrl-Alt-Z,every( 0.5 )", new[] { "ALT-中", "F1", "Ctrl-Alt-Z", "every( 0.5 )" })]
    public void ParseKeyChords_CommasAndCase_AreReadAsFzfDoes(string value, string[] expected)
    {
        IReadOnlyList<string> keys = FzfKeyNames.ParseKeyChords(value, "key names required");

        CollectionAssert.AreEqual(expected, keys.ToArray());
    }

    [TestMethod]
    [DataRow("key names required", "")]
    [DataRow("unsupported key: zz", "zz")]
    [DataRow("unsupported key: F13", "ctrl-a,alt-x,f1,f12,F13")]
    [DataRow("unsupported key: ctrl-1", "CTRL-ALT-Z,ctrl-1")]
    [DataRow("unsupported key: ctrl-alt-1", "ctrl-alt-1")]
    [DataRow("unsupported key: f0", "f0")]
    [DataRow("every() requires a positive number of seconds", "every(0)")]
    [DataRow("every() requires a positive number of seconds", "every(x)")]
    [DataRow("every() requires a positive number of seconds", "every(-1)")]
    [DataRow("every() interval is too large", "every(1e20)")]
    public void ParseKeyChords_UnsupportedKey_GivesFzfMessage(string message, string value)
    {
        FzfOptionsException error = Assert.ThrowsExactly<FzfOptionsException>(() => FzfKeyNames.ParseKeyChords(value, "key names required"));

        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    [DataRow("a", true)]
    [DataRow("Space", true)]
    [DataRow("中", true)]
    [DataRow("\t", false)]
    [DataRow("ctrl-a", false)]
    public void IsPrintableCharacter_Key_IsTrueOnlyForAVisibleCharacter(string key, bool expected)
    {
        bool printable = FzfKeyNames.IsPrintableCharacter(key);

        Assert.AreEqual(expected, printable);
    }
}
