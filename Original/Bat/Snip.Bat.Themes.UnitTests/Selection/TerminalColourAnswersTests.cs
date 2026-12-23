using System.Text;

namespace Snip.Bat.Themes.Selection;

[TestClass]
public sealed class TerminalColourAnswersTests
{
    private const string Attributes = "\u001b[?61;6;7c";

    // The terminal-colorsaurus crate's cases: the darker of the two is the background, and equal colours go by middle grey.
    [TestMethod]
    [DataRow("ffff", "0000", ColourScheme.Dark)]
    [DataRow("0000", "ffff", ColourScheme.Light)]
    [DataRow("44ff", "22ff", ColourScheme.Dark)]
    [DataRow("ccff", "eeff", ColourScheme.Light)]
    [DataRow("22ff", "22ff", ColourScheme.Dark)]
    [DataRow("ccff", "ccff", ColourScheme.Light)]
    public void ColourScheme_BothColoursAnswered_ComparesThem(string text, string background, ColourScheme expected)
    {
        TerminalColourAnswers answers = Received($"\u001b]10;rgb:{text}/{text}/{text}\u0007\u001b]11;rgb:{background}/{background}/{background}\u001b\\{Attributes}");

        Assert.AreEqual(expected, answers.ColourScheme);
        Assert.IsTrue(answers.IsComplete);
        Assert.IsEmpty(answers.TypedInput());
    }

    [TestMethod]
    [DataRow(Attributes)]
    [DataRow("\u001b]11;#fff\u0007" + Attributes)]
    [DataRow("\u001b]10;#000\u0007" + Attributes)]
    [DataRow("\u001b]10;#000\u0007\u001b]11;white\u0007" + Attributes)]
    public void ColourScheme_AColourMissing_IsNull(string received)
    {
        TerminalColourAnswers answers = Received(received);

        Assert.IsNull(answers.ColourScheme);
        Assert.IsTrue(answers.IsComplete);
    }

    [TestMethod]
    [DataRow("ls é\r", "ls é\r", false)]
    [DataRow("a\u001b]10;#000\u0007b\u001b]11;#fff\u001b\\c" + Attributes + "d", "abcd", true)]
    [DataRow("a\u001b]11;rgb:ff", "a", false)]
    [DataRow("a\u001b]11;#fff\u001b", "a", false)]
    [DataRow("a\u001b[?61;", "a", false)]
    [DataRow("\u001b[A\u001b", "\u001b[A\u001b", false)]
    [DataRow("a\u0003", "a\u0003", true)]
    public void TypedInput_GivesWhatIsNoAnswer(string received, string typed, bool isComplete)
    {
        TerminalColourAnswers answers = Received(received);

        Assert.AreEqual(typed, Encoding.UTF8.GetString(answers.TypedInput()));
        Assert.AreEqual(isComplete, answers.IsComplete);
    }

    [TestMethod]
    public void Question_AsksForBothColoursThenTheAttributes()
    {
        Assert.AreEqual("\u001b]10;?\u0007\u001b]11;?\u0007\u001b[c", Encoding.ASCII.GetString(TerminalColourAnswers.Question));
    }

    // A byte at a time, as a slow line may bring them.
    private static TerminalColourAnswers Received(string text)
    {
        TerminalColourAnswers answers = new();
        foreach (byte received in Encoding.UTF8.GetBytes(text))
        {
            answers.Add([received]);
        }

        return answers;
    }
}
