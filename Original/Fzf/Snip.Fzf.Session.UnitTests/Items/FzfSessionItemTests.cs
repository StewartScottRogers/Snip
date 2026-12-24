using System.Text;
using Snip.Fzf.Filter;
using Snip.Fzf.Options;
using Snip.Fzf.Query;

namespace Snip.Fzf.Session.Items;

// Expected texts measured with the pinned fzf 0.76.0 in --filter mode on 2026-12-18.
[TestClass]
public sealed class FzfSessionItemTests
{
    private const string Red = "\x1b[31mred\x1b[0m x";

    [TestMethod]
    public void Create_PlainRecord_KeepsTheRecordForEveryText()
    {
        FzfSessionItem item = FzfSessionItem.Create(3, Bytes("src/main.rs"), new FzfFilterSettings());

        Assert.AreEqual(3, item.Index);
        Assert.AreEqual("src/main.rs", item.OriginalText);
        Assert.AreEqual("src/main.rs", item.MatchText);
        Assert.AreEqual("src/main.rs", item.ColoredText);
        Assert.AreEqual("src/main.rs", Text(item.Printed));
        Assert.IsFalse(item.IsMultiLine);
    }

    [TestMethod]
    public void Create_WithNth_MatchesTheChosenFieldsWithoutTrailingWhiteSpace()
    {
        // fzf -f "'a\ " --with-nth=1 on "a b" matches nothing: the field "a " is shown and matched as "a".
        FzfFilterSettings settings = new() { WithNth = [new FzfFieldRange(1, 1)] };

        FzfSessionItem item = FzfSessionItem.Create(0, Bytes("a b"), settings);

        Assert.AreEqual("a", item.MatchText);
        Assert.AreEqual("a", item.ColoredText);
        Assert.AreEqual("a b", item.OriginalText);
        Assert.AreEqual("a b", Text(item.Printed));
    }

    [TestMethod]
    public void Create_WithNthAndDelimiter_JoinsTheFieldsAsTheyAre()
    {
        // fzf -f main --with-nth=2.. -d / on src/main.rs matches main.rs.
        FzfFilterSettings settings = new() { WithNth = [new FzfFieldRange(2, null)], Delimiter = FzfFieldDelimiter.FromOption("/") };

        FzfSessionItem item = FzfSessionItem.Create(0, Bytes("src/sub/lib.rs"), settings);

        Assert.AreEqual("sub/lib.rs", item.MatchText);
    }

    [TestMethod]
    public void Create_Ansi_StripsCodesFromTheMatchedAndPrintedTextAndKeepsThemForDrawing()
    {
        // fzf --ansi -f red prints "red x".
        FzfSessionItem item = FzfSessionItem.Create(0, Bytes(Red), new FzfFilterSettings { Ansi = true });

        Assert.AreEqual("red x", item.MatchText);
        Assert.AreEqual(Red, item.ColoredText);
        Assert.AreEqual(Red, item.OriginalText);
        Assert.AreEqual("red x", Text(item.Printed));
    }

    [TestMethod]
    public void Create_AnsiWithNth_StartsTheChosenFieldWithTheLinesColoursThere()
    {
        // fzf --ansi -f red --with-nth=1 prints "red x"; --accept-nth=1 prints "red".
        FzfFilterSettings settings = new() { Ansi = true, WithNth = [new FzfFieldRange(1, 1)], AcceptNth = [new FzfFieldRange(1, 1)] };

        FzfSessionItem item = FzfSessionItem.Create(0, Bytes(Red), settings);

        Assert.AreEqual("red", item.MatchText);
        Assert.AreEqual("\x1b[m\x1b[31mred\x1b[0m ", item.ColoredText);
        Assert.AreEqual("red", Text(item.Printed));
    }

    [TestMethod]
    public void Create_AnsiWithNthEndingInBlanksUnderABackgroundColour_KeepsThoseBlanksInTheMatchText()
    {
        // fzf -f "'a\ \ " --with-nth=1.. --ansi matches "a <bg> <reset>": blanks under a background colour stay.
        FzfFilterSettings settings = new() { Ansi = true, WithNth = [new FzfFieldRange(1, null)] };

        FzfSessionItem item = FzfSessionItem.Create(0, Bytes("a \x1b[41m \x1b[0m"), settings);

        Assert.AreEqual("a  ", item.MatchText);
    }

    [TestMethod]
    public void Create_Templates_ShowAndPrintTheFilledTemplates()
    {
        // fzf --ansi -f "^3:red!$" --with-nth="{n}:{1}!" --accept-nth="{2}/{n}" prints "x/3" for the fourth line.
        FzfFilterSettings settings = new() { Ansi = true, WithNthTemplate = FzfFieldTemplate.Parse("{n}:{1}!"), AcceptNthTemplate = FzfFieldTemplate.Parse("{2}/{n}") };

        FzfSessionItem item = FzfSessionItem.Create(3, Bytes(Red), settings);

        Assert.AreEqual("3:red!", item.MatchText);
        Assert.AreEqual("3:\x1b[m\x1b[31mred\x1b[0m!", item.ColoredText);
        Assert.AreEqual("x/3", Text(item.Printed));
    }

    [TestMethod]
    public void Create_WithoutAnsi_MatchesTheCodesAsText()
    {
        // fzf -f 31 matches the line by its colour code.
        FzfSessionItem item = FzfSessionItem.Create(0, Bytes(Red), new FzfFilterSettings());

        Assert.AreEqual(Red, item.MatchText);
        Assert.AreEqual(Red, item.ColoredText);
        Assert.AreEqual(Red, Text(item.Printed));
    }

    [TestMethod]
    public void Create_Read0RecordWithANewline_IsOneMultiLineItem()
    {
        // printf 'one\ntwo\0three\0' | fzf --read0 -f two prints "one\ntwo".
        FzfSessionItem item = FzfSessionItem.Create(0, Bytes("one\ntwo"), new FzfFilterSettings { Read0 = true });

        Assert.IsTrue(item.IsMultiLine);
        Assert.AreEqual("one\ntwo", item.MatchText);
        Assert.AreEqual("one\ntwo", Text(item.Printed));
    }

    [TestMethod]
    public void Create_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfSessionItem.Create(0, null!, new FzfFilterSettings()));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfSessionItem.Create(0, Bytes("x"), null!));
    }

    private static byte[] Bytes(string text) => Encoding.UTF8.GetBytes(text);

    private static string Text(IReadOnlyList<byte> bytes) => Encoding.UTF8.GetString([.. bytes]);

    [TestMethod]
    public void ShownWith_AnItemMadeWithoutItsRecord_TakesItsOriginalText()
    {
        FzfSessionItem item = new(new FzfFilterItem(3, "a b", []), "a b", "a b");

        FzfCarriedColour carried = FzfCarriedColour.None;
        FzfSessionItem changed = item.ShownWith(new FzfFilterSettings { WithNth = [new FzfFieldRange(2, 2)] }, ref carried);

        Assert.AreEqual("b", changed.MatchText);
        Assert.AreEqual(3, changed.Index);
    }
}
