using System.Text;
using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>put</c>: a typed character, a bare <c>put</c> on a character key and <c>put(...)</c> insert at the cursor (measured: typing <c>ab</c> logs changes to <c>a</c> and <c>ab</c>; <c>a:put</c> then <c>a</c> <c>b</c> gives <c>ab</c>; <c>put(xy)</c> at the start of <c>ab</c> gives <c>xyab</c>; <c>put()</c> logs nothing; <c>ctrl-x:trigger(a)</c> with <c>a:put</c> leaves a NUL query). Measured on fzf 0.76.0 (Linux, WSL, under <c>script</c>, input <c>apple</c>, <c>banana</c>, <c>cherry</c>, 2026-12-18), <c>change</c> and <c>backward-eof</c> logged with <c>execute-silent</c>, the query read with <c>--print-query</c>.</summary>
[TestClass]
public sealed class FzfPutActionTests
{
    [TestMethod]
    public async Task Execute_OfATypedCharacter_InsertsIt_AndRaisesChange()
    {
        EditingHarness harness = new();

        await harness.Press("a", "b");

        Assert.AreEqual("ab|", harness.Shown);
        Assert.AreEqual("change:a|change:ab", harness.LogText);
    }

    [TestMethod]
    public async Task Execute_BareOnACharacterKey_TypesThePressedCharacter()
    {
        EditingHarness harness = new(arguments: ["--bind", "a:put"]);

        await harness.Press("a", "b");

        Assert.AreEqual("ab|", harness.Shown);
    }

    [TestMethod]
    public async Task Execute_BareForAKeyThatTypesNothing_InsertsTheNulCharacter()
    {
        EditingHarness harness = new();
        harness.Query.PressedCharacter = new Rune(0);

        await harness.Run("put");

        Assert.AreEqual("\0", harness.Query.Editor.Text);
    }

    [TestMethod]
    public async Task Execute_WithText_InsertsItAtTheCursor()
    {
        EditingHarness harness = new("ab", cursor: 0, "--bind", "ctrl-x:put(xy)");

        await harness.Press("ctrl-x");

        Assert.AreEqual("xy|ab", harness.Shown);
        Assert.AreEqual("change:xyab", harness.LogText);
    }

    [TestMethod]
    public async Task Execute_WithEmptyText_RaisesNoChange()
    {
        EditingHarness harness = new("ab", arguments: ["--bind", "ctrl-x:put()"]);

        Assert.AreEqual(FzfActionResult.Continue, await harness.Run("put", string.Empty));
        await harness.Press("ctrl-x");

        Assert.AreEqual("ab|", harness.Shown);
        Assert.IsEmpty(harness.Log);
    }
}
