using System.Text;

namespace Snip.Bat.Pager.Builtin;

/// <summary>minus 5.7.2's default key bindings and bat's Home and End, over a screen of ten rows: nine of text and the prompt.</summary>
[TestClass]
public sealed class PagerViewTests
{
    // 100 lines on 9 rows: the last page starts at row 91.
    [TestMethod]
    [DataRow("j", 41)]
    [DataRow("k", 39)]
    [DataRow("\x1b[B", 41)]
    [DataRow("\x1b[A", 39)]
    [DataRow("\x1bOB", 41)]
    [DataRow("\r", 41)]
    [DataRow("7j", 47)]
    [DataRow("7k", 33)]
    [DataRow("7\r", 47)]
    [DataRow("99999999999999999999j", 41)]
    [DataRow("500j", 91)]
    [DataRow("500k", 0)]
    [DataRow("d", 45)]
    [DataRow("\x04", 45)]
    [DataRow("u", 35)]
    [DataRow("\x15", 35)]
    [DataRow(" ", 49)]
    [DataRow("\x1b[6~", 49)]
    [DataRow("\x1b[5~", 31)]
    [DataRow("g", 0)]
    [DataRow("\x1b[H", 0)]
    [DataRow("\x1b[1~", 0)]
    [DataRow("G", 91)]
    [DataRow("\x1b[F", 91)]
    [DataRow("\x1b[4~", 91)]
    [DataRow("12G", 11)]
    [DataRow("2G", 1)]
    [DataRow("1G", 91)]
    [DataRow("0G", 91)]
    [DataRow("500G", 91)]
    [DataRow("\x1b[<64;1;1M", 35)]
    [DataRow("\x1b[<65;1;1M", 45)]
    [DataRow("7xj", 41)]
    [DataRow("x", 40)]
    [DataRow("\x1b[<0;1;1M", 40)]
    public void Press_MovementKey_MovesAsInMinus(string typed, int expectedTop)
    {
        PagerView view = Numbered(100);
        view.ScrollTo(40);

        Type(view, typed);

        Assert.AreEqual(expectedTop, view.Top);
        Assert.IsFalse(view.HasQuit);
    }

    [TestMethod]
    [DataRow("q")]
    [DataRow("\x03")]
    public void Press_QuitKey_Quits(string typed)
    {
        PagerView view = Numbered(3);

        Type(view, typed);

        Assert.IsTrue(view.HasQuit);
    }

    [TestMethod]
    public void Draw_Numbered_ShowsTheRowsAndThePromptWithTheNumberTyped()
    {
        PagerView view = Numbered(20);

        Type(view, "42");

        string screen = view.Draw();
        Assert.Contains("\x1b[2Jline 1\r\nline 2\r\n", screen);
        Assert.Contains("line 9\r\n\x1b[0m\x1b[10;1H\x1b[2;40;37msnip", screen);
        Assert.Contains("\x1b[30;43m 42 \x1b[0m", screen);
        Assert.DoesNotContain("line 10", screen);
    }

    [TestMethod]
    public void Press_CtrlF_FollowsWhatArrivesUntilPressedAgain()
    {
        PagerView view = Numbered(20);

        Type(view, "\x06");
        view.Append("more\n");
        int followed = view.Top;
        string screen = view.Draw();
        Type(view, "g\x06g");
        view.Append("more\n");

        Assert.AreEqual(12, followed);
        Assert.Contains("\x1b[1m[F]", screen);
        Assert.IsFalse(view.Follows);
        Assert.AreEqual(0, view.Top);
    }

    [TestMethod]
    public void Press_CtrlL_ShowsAndHidesLineNumbers()
    {
        PagerView view = Numbered(3);

        Type(view, "\x0C");
        string numbered = view.Draw();
        Type(view, "\x0C");

        Assert.Contains("     \x1b[1m1.\x1b[0m line 1\r\n     \x1b[1m2.\x1b[0m line 2\r\n", numbered);
        Assert.Contains("\x1b[2Jline 1\r\n", view.Draw());
    }

    [TestMethod]
    public void Press_CtrlHThenSideways_ScrollsNoFurtherThanTheWidestLine()
    {
        PagerView view = View(4, 3);
        view.Append("abcdefgh\n");

        Type(view, "l");
        int wrapped = view.Left;
        Type(view, "\x08" + "3l");
        string scrolled = view.Draw();
        Type(view, "2\x1b[C\x1b[C");
        int furthest = view.Left;
        Type(view, "h9\x1b[D");

        Assert.AreEqual(0, wrapped);
        Assert.Contains("\x1b[2Jdefg\r\n", scrolled);
        Assert.AreEqual(4, furthest);
        Assert.AreEqual(0, view.Left);
        Type(view, "2l\x08");
        Assert.AreEqual(0, view.Left);
        Assert.Contains("abcd\r\nefgh\r\n", view.Draw());
    }

    [TestMethod]
    public void Press_Slash_GoesToEachMatchAndShowsItsNumber()
    {
        PagerView view = Numbered(100);

        Type(view, "/line 5\r");
        int first = view.Top;
        string screen = view.Draw();
        Type(view, "n");
        int second = view.Top;
        Type(view, "2n");
        int fourth = view.Top;
        Type(view, "p");
        int back = view.Top;
        Type(view, "N");
        int again = view.Top;
        Type(view, "g/line 5\rp");
        Assert.AreEqual(4, view.Top);
        Assert.AreEqual(4, first);
        Assert.Contains("\x1b[7mline 5\x1b[27m\r\n", screen);
        Assert.Contains("\x1b[30;44m 1/11 ", screen);
        Assert.AreEqual(49, second);
        Assert.AreEqual(51, fourth);
        Assert.AreEqual(50, back);
        Assert.AreEqual(49, again);
    }

    [TestMethod]
    public void Press_QuestionMark_GoesTheOtherWay()
    {
        PagerView view = Numbered(100);
        view.ScrollTo(52);

        Type(view, "?line 5\r");
        int started = view.Top;
        Type(view, "n");
        int upwards = view.Top;
        Type(view, "p");

        Assert.AreEqual(52, started);
        Assert.AreEqual(51, upwards);
        Assert.AreEqual(52, view.Top);
    }

    [TestMethod]
    public void Press_SearchPrompt_PreviewsTwoCharactersAndEscapeGivesUp()
    {
        PagerView view = Numbered(100);

        Type(view, "/5");
        string one = view.Draw();
        Type(view, "0");
        string two = view.Draw();
        Type(view, "\x1b");
        view.Press(new PagerKey(PagerKeyCode.Escape));

        Assert.Contains("\x1b[10;1H/5\x1b[10;3H\x1b[?25h", one);
        Assert.Contains("\x1b[2Jline 1\r\n", one);
        Assert.Contains("\x1b[2Jline \x1b[7m50\x1b[27m\r\n", two);
        Assert.AreEqual(0, view.Top);
        Assert.Contains("\x1b[2Jline 1\r\n", view.Draw());
    }

    [TestMethod]
    [DataRow("/zz")]
    [DataRow("/(")]
    [DataRow("?")]
    public void Draw_SearchBeingTypedWithoutAPreview_ShowsTheRowsAsTheyWere(string typed)
    {
        PagerView view = Numbered(20);

        Type(view, typed);

        Assert.Contains("\x1b[2Jline 1\r\n", view.Draw());
    }

    [TestMethod]
    public void Draw_SearchBeingTypedInALongText_IsNotPreviewed()
    {
        PagerView view = Numbered(5001);

        Type(view, "/50");

        Assert.Contains("\x1b[2Jline 1\r\n", view.Draw());
    }

    [TestMethod]
    [DataRow("/zz\rn")]
    [DataRow("/zz\rp")]
    [DataRow("/\rn")]
    [DataRow("?zz\rn")]
    [DataRow("np")]
    public void Press_SearchWithoutAMatch_StaysWhereItIs(string typed)
    {
        PagerView view = Numbered(20);
        view.ScrollTo(3);

        Type(view, typed);

        Assert.AreEqual(3, view.Top);
    }

    [TestMethod]
    public void Press_InvalidRegularExpression_SaysSoUntilEnter()
    {
        PagerView view = Numbered(20);

        Type(view, "/(\r");
        string? message = view.Message;
        string screen = view.Draw();
        Type(view, "\r");

        Assert.AreEqual("Invalid regular expression. Press Enter", message);
        Assert.Contains("\x1b[30;1;41mInvalid regular expression", screen);
        Assert.IsNull(view.Message);
        Assert.AreEqual(0, view.Top);
    }

    [TestMethod]
    public void Append_AfterASearch_CountsTheNewMatches()
    {
        PagerView view = Numbered(2);
        Type(view, "/line\r");

        view.Append("line 3\n");

        Assert.Contains(" 1/3 ", view.Draw());
    }

    [TestMethod]
    public void Resize_SameSize_KeepsTheNumberTyped()
    {
        PagerView view = Numbered(20);
        Type(view, "3");

        view.Resize(40, 10);
        Type(view, "j");

        Assert.AreEqual(3, view.Top);
    }

    private static PagerView View(int columns, int rows)
    {
        PagerView view = new("snip");
        view.Resize(columns, rows);
        return view;
    }

    private static PagerView Numbered(int lines)
    {
        PagerView view = View(40, 10);
        view.Append(string.Concat(Enumerable.Range(1, lines).Select(line => $"line {line}\n")));
        return view;
    }

    private static void Type(PagerView view, string typed)
    {
        PagerKeyReader reader = new();
        foreach (PagerKey key in reader.Read(Encoding.UTF8.GetBytes(typed)).Concat(reader.Read([])))
        {
            view.Press(key);
        }
    }
}
