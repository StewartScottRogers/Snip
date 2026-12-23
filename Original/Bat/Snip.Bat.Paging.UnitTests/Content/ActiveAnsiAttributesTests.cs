using Snip.Bat.Paging.Content;

namespace Snip.Bat.Paging.Tests.Content;

/// <summary>Pins ActiveAnsiAttributes to what bat 0.27.0 writes before text, measured with the pinned binary, 2026-12-22.</summary>
[TestClass]
public sealed class ActiveAnsiAttributesTests
{
    private const string Everything = "\u001B[1;2;3;4;7;9;38;5;200;48;2;1;2;3;58;5;9m";
    private const string EveryColour = "\u001B[38;5;200m\u001B[48;2;1;2;3m\u001B[58;5;9m";

    [TestMethod]
    [DataRow("\u001B[31m", "\u001B[31m")]
    [DataRow("\u009B31m", "\u001B[31m")]
    [DataRow("\u001B[93;104m", "\u001B[93m\u001B[104m")]
    [DataRow("\u001B[41;32m", "\u001B[32m\u001B[41m")]
    [DataRow(Everything, EveryColour + "\u001B[1m\u001B[2m\u001B[4m\u001B[3m\u001B[9m\u001B[7m")]
    [DataRow("\u001B[1 m", "\u001B[1m")]
    [DataRow("\u001B[1;;3m", "\u001B[3m")]
    [DataRow("\u001B[5m", "")]
    [DataRow("\u001B[57;98;108m", "")]
    public void Update_SgrSequence_SwitchesItsAttributesOn(string sequence, string expected)
    {
        Assert.AreEqual(expected, After(sequence));
    }

    [TestMethod]
    [DataRow("\u001B[38m", "")]
    [DataRow("\u001B[38;5m", "\u001B[38;5;m")]
    [DataRow("\u001B[38;7m", "\u001B[38;7m")]
    [DataRow("\u001B[48;2;1m", "\u001B[48;2;1m")]
    [DataRow("\u001B[38;5;200;1m", "\u001B[38;5;200m\u001B[1m")]
    public void Update_ExtendedColour_KeepsTheNumbersItHas(string sequence, string expected)
    {
        Assert.AreEqual(expected, After(sequence));
    }

    [TestMethod]
    [DataRow("\u001B[22m", EveryColour + "\u001B[4m\u001B[3m\u001B[9m\u001B[7m")]
    [DataRow("\u001B[23;24;27;29m", EveryColour + "\u001B[1m\u001B[2m")]
    [DataRow("\u001B[22;23;24;27;29;39;49m", "\u001B[58;5;9m")]
    [DataRow("\u001B[22;23;24;27;29;39;49;59m", "")]
    [DataRow("\u001B[0m", "")]
    [DataRow("\u001B[m", "")]
    [DataRow("\u001B[4:3m", "")]
    [DataRow("\u001B[99999m", "")]
    public void Update_SgrOffSequence_SwitchesItsAttributesOff(string sequence, string expected)
    {
        Assert.AreEqual(expected, After(Everything, sequence));
    }

    [TestMethod]
    [DataRow("\u001B(0", "\u001B(0")]
    [DataRow("\u001B)A", "\u001B)A")]
    [DataRow("\u001B(%5", "\u001B(%")]
    [DataRow("\u001B M", "")]
    public void Update_CharacterSet_KeepsOneCharacterOfIt(string sequence, string expected)
    {
        Assert.AreEqual(expected, After(sequence, "\u001B[0m"));
    }

    [TestMethod]
    [DataRow("\u001B]8;;http://x.y/z\u001B\\")]
    [DataRow("\u001B]8;id=1;http://q\u0007")]
    [DataRow("\u009D8;;http://x\u009C")]
    public void Update_Hyperlink_IsKeptAsWrittenThroughAReset(string sequence)
    {
        ActiveAnsiAttributes attributes = new();

        attributes.Update(sequence);
        attributes.Update("\u001B[0m");

        Assert.AreEqual(sequence, attributes.ToString());
        Assert.AreEqual("\u001B]8;;\u001B\\", attributes.HyperlinkEnd);
    }

    [TestMethod]
    [DataRow("\u001B]8;;\u001B\\")]
    [DataRow("\u001B]8;id=1;\u0007")]
    [DataRow("\u001B]8;x\u001B\\")]
    public void Update_HyperlinkWithoutAnAddress_EndsTheHyperlink(string sequence)
    {
        ActiveAnsiAttributes attributes = new();

        attributes.Update("\u001B]8;;http://x\u0007");
        attributes.Update(sequence);

        Assert.AreEqual(string.Empty, attributes.ToString());
        Assert.AreEqual(string.Empty, attributes.HyperlinkEnd);
    }

    [TestMethod]
    [DataRow("\u001B7")]
    [DataRow("\u001B[2K")]
    [DataRow("\u001B[31")]
    [DataRow("\u001B]0;title\u0007")]
    [DataRow("\u0090[32m\u009C")]
    [DataRow("\u001BPq\u001B\\")]
    [DataRow("\u001B")]
    public void Update_OtherSequence_ChangesNothing(string sequence)
    {
        Assert.AreEqual("\u001B[31m", After("\u001B[31m", sequence));
    }

    private static string After(params string[] sequences)
    {
        ActiveAnsiAttributes attributes = new();
        foreach (string sequence in sequences)
        {
            attributes.Update(sequence);
        }

        return attributes.ToString();
    }
}
