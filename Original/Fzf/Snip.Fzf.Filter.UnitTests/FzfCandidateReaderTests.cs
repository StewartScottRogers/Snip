using System.Text;

namespace Snip.Fzf.Filter;

[TestClass]
public sealed class FzfCandidateReaderTests
{
    [TestMethod]
    [DataRow(true, "a", "b")]
    [DataRow(false, "a\r", "b\r")]
    public void Split_CarriageReturnBeforeNewline_IsDroppedOnlyOnWindows(bool onWindows, string first, string second)
    {
        // printf 'a\r\nb\r\n' | fzf -f '' prints a\nb\n with Windows fzf 0.76.0 and a\r\nb\r\n with Linux fzf 0.76.0.
        string[] records = SplitText("a\r\nb\r\n", readZero: false, onWindows);

        Assert.AreSequenceEqual([first, second], records);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Split_ReadZero_NeverDropsACarriageReturn(bool onWindows)
    {
        string[] records = SplitText("a\r\0b\r\n\0", readZero: true, onWindows);

        Assert.AreSequenceEqual(["a\r", "b\r\n"], records);
    }

    [TestMethod]
    public void Split_OnWindows_KeepsACarriageReturnThatIsNotBeforeANewline()
    {
        string[] records = SplitText("a\rb\nc\r", readZero: false, onWindows: true);

        Assert.AreSequenceEqual(["a\rb", "c\r"], records);
    }

    private static string[] SplitText(string input, bool readZero, bool onWindows) =>
        [.. FzfCandidateReader.Split(Encoding.UTF8.GetBytes(input), readZero, onWindows).Select(Encoding.UTF8.GetString)];
}
