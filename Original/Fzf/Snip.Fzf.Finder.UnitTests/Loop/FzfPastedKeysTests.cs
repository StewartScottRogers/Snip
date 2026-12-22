using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Loop;

[TestClass]
public sealed class FzfPastedKeysTests
{
    [TestMethod]
    [DataRow("\r", FzfKey.Enter)]
    [DataRow("\t", FzfKey.Tab)]
    [DataRow("\u007f", FzfKey.Backspace)]
    [DataRow("\u001b", FzfKey.Escape)]
    public void Of_ACharacterWithAKeyOfItsOwn_GivesThatKey(string text, FzfKey expected)
    {
        FzfKeyEvent key = FzfPastedKeys.Of(text).Single();

        Assert.AreEqual((expected, FzfKeyModifiers.None), (key.Key, key.Modifiers));
    }

    [TestMethod]
    public void Of_AControlCharacter_GivesTheCtrlLetter()
    {
        FzfKeyEvent key = FzfPastedKeys.Of("\n").Single();

        Assert.AreEqual((FzfKey.Character, FzfKeyModifiers.Ctrl, "j"), (key.Key, key.Modifiers, key.Character.ToString()));
    }

    [TestMethod]
    public void Of_Text_GivesOneKeyPerCharacter()
    {
        string?[] typed = [.. FzfPastedKeys.Of("a😀").Select(key => key.Character.ToString())];

        CollectionAssert.AreEqual(new[] { "a", "😀" }, typed);
    }
}
