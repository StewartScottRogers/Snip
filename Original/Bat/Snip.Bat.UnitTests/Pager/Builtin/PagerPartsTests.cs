using System.Text;

namespace Snip.Bat.Pager.Builtin;

[TestClass]
public sealed class PagerPartsTests
{
    [TestMethod]
    [DataRow("\x1b[1;5C\x1b[1;5D\x1b[3~\x1b[7~\x1b[8~\x7f\x1b[1;2A", "ControlRight ControlLeft Delete Home End Backspace Other")]
    [DataRow("\x1bx\x1b\x1b[D\0\x09", "Other Escape Left Other Control")]
    [DataRow("a\x1b", "Character Escape")]
    [DataRow("\x1b[", "Other")]
    public void Read_Bytes_GivesTheKeys(string bytes, string expected)
    {
        PagerKeyReader reader = new();

        IEnumerable<PagerKey> keys = reader.Read(Encoding.UTF8.GetBytes(bytes)).Concat(reader.Read([])).ToList();

        Assert.AreEqual(expected, string.Join(' ', keys.Select(key => key.Code)));
    }

    [TestMethod]
    public void Read_SequencesCutInTwo_WaitsForTheRest()
    {
        PagerKeyReader reader = new();
        byte[] all = Encoding.UTF8.GetBytes("é\x1bOH\x1b[5~");
        List<PagerKey> keys = [];

        foreach (byte one in all)
        {
            keys.AddRange(reader.Read([one]));
        }

        CollectionAssert.AreEqual(new[] { PagerKey.Typed('é'), new PagerKey(PagerKeyCode.Home), new PagerKey(PagerKeyCode.PageUp) }, keys);
    }

    [TestMethod]
    public void Read_BytesThatAreNotUtf8_GivesOther()
    {
        CollectionAssert.AreEqual(new[] { new PagerKey(PagerKeyCode.Other) }, new PagerKeyReader().Read([0xFF]).ToArray());
    }

    [TestMethod]
    [DataRow("one two three", 7, "one two|three")]
    [DataRow("abcdefghij", 4, "abcd|efgh|ij")]
    [DataRow("well-known words", 6, "well-|known|words")]
    [DataRow("a -x", 2, "a|-x")]
    [DataRow("", 5, "")]
    [DataRow("    ", 2, "")]
    [DataRow("  in", 6, "  in")]
    [DataRow("\x1b[31mred green\x1b[0m", 5, "\x1b[31mred|green\x1b[0m")]
    [DataRow("漢字漢", 4, "漢字|漢")]
    [DataRow("ab", 0, "a|b")]
    public void Wrap_Line_BreaksAtSpacesAndHyphensAndCutsLongWords(string line, int width, string expected)
    {
        Assert.AreEqual(expected, string.Join('|', PagerText.Wrap(line, width)));
    }

    [TestMethod]
    [DataRow("a\x1b[31mbcd", 1, 2, "\x1b[31mbc")]
    [DataRow("abc", 5, 2, "")]
    public void Crop_Row_KeepsTheColumnsAskedForAndEveryEscapeSequence(string row, int left, int width, string expected)
    {
        Assert.AreEqual(expected, PagerText.Crop(row, left, width));
    }

    [TestMethod]
    [DataRow("\x1b]8;;http://x\x1b\\a", "a")]
    [DataRow("\x1b]0;title\ab", "b")]
    [DataRow("\x1b(c", "c")]
    [DataRow("d\x1b", "d")]
    [DataRow("e\x1b[3", "e")]
    [DataRow("f\x1b]8", "f")]
    [DataRow("g\x1b]8\x1b", "g")]
    [DataRow("\ud83d\ude00h", "\ud83d\ude00h")]
    public void Visible_EscapeSequences_AreLeftOut(string row, string expected)
    {
        Assert.AreEqual(expected, PagerText.Visible(row));
    }

    [TestMethod]
    public void Highlight_MatchAcrossAColourChange_StaysReversed()
    {
        string highlighted = PagerText.Highlight("a\x1b[31mb\x1b[0mc", PagerSearch.Compile("ab")!);

        Assert.AreEqual("\x1b[7ma\x1b[31m\x1b[7mb\x1b[0m\x1b[7m\x1b[27mc", highlighted);
    }

    [TestMethod]
    public void Highlight_EscapeSequencesOutsideAMatch_AreLeftAsTheyAre()
    {
        Assert.AreEqual("\x1b[1mx\x1b[7ma\x1b[27m", PagerText.Highlight("\x1b[1mxa", PagerSearch.Compile("a")!));
    }

    [TestMethod]
    public void Compile_WhatCannotBeRunWithoutBacktracking_IsNoSearch()
    {
        Assert.IsNull(PagerSearch.Compile(@"(a)\1"));
    }

    [TestMethod]
    public void Press_SearchPrompt_EditsAsMinusDoes()
    {
        PagerSearchPrompt prompt = new();
        foreach (char letter in "ab cd")
        {
            _ = prompt.Press(PagerKey.Typed(letter));
        }

        List<int> cursors = [];
        foreach (PagerKeyCode code in (PagerKeyCode[])[PagerKeyCode.Right, PagerKeyCode.ControlLeft, PagerKeyCode.ControlLeft, PagerKeyCode.Left, PagerKeyCode.Left,
            PagerKeyCode.ControlRight, PagerKeyCode.ControlRight, PagerKeyCode.ControlRight, PagerKeyCode.ControlRight, PagerKeyCode.Home, PagerKeyCode.Backspace,
            PagerKeyCode.Delete, PagerKeyCode.End, PagerKeyCode.Delete, PagerKeyCode.Backspace, PagerKeyCode.Up])
        {
            Assert.AreEqual(PagerSearchStatus.Typing, prompt.Press(new PagerKey(code)));
            cursors.Add(prompt.Cursor);
        }

        CollectionAssert.AreEqual(new[] { 5, 3, 2, 1, 0, 2, 3, 5, 5, 0, 0, 0, 4, 4, 3, 3 }, cursors);
        Assert.AreEqual("b c", prompt.Term);
        Assert.AreEqual(3, prompt.CursorColumns);
        Assert.AreEqual(PagerSearchStatus.Confirmed, prompt.Press(new PagerKey(PagerKeyCode.Enter)));
        Assert.AreEqual(PagerSearchStatus.Cancelled, prompt.Press(new PagerKey(PagerKeyCode.Escape)));
    }

    [TestMethod]
    public void Format_PromptWiderThanTheScreen_IsCut()
    {
        Assert.AreEqual("\x1b[2;40;37mabc\x1b[0m", PagerPromptLine.Format(3, "abcdef", false, string.Empty, string.Empty, false));
    }

    [TestMethod]
    public void Append_TextInPieces_GoesOnTheLastLine()
    {
        PagerDocument document = new();

        _ = document.Append("a");
        _ = document.Append("b\r\nc\r");
        int unchanged = document.Append(string.Empty);
        _ = document.Append("\nd\r");

        Assert.AreEqual(2, unchanged);
        CollectionAssert.AreEqual(new[] { "ab", "c", "d\r" }, document.Rows.Select(row => row.Text).ToArray());
    }

    [TestMethod]
    public void Append_TabsAndNumbers_LaysThemOutAgainWhenTheNumbersWiden()
    {
        PagerDocument document = new();
        document.Layout(12, lineNumbers: true, wraps: true);
        _ = document.Append(string.Concat(Enumerable.Repeat("x\n", 8)) + "a\tbcdef\n");

        int changed = document.Append("y\n");

        Assert.AreEqual(0, changed);
        Assert.AreEqual(9, document.NumberColumns);
        Assert.AreEqual("a", document.Rows[8].Text);
        Assert.AreEqual("      \x1b[1m9.\x1b[0m ", document.Prefix(document.Rows[8]));
        Assert.AreEqual("         ", document.Prefix(document.Rows[9]));
        Assert.IsNull(document.FirstRowOf(10));
        Assert.IsNull(document.FirstRowOf(-1));
    }

    [TestMethod]
    public void Take_CharacterCutInTwo_WaitsForItsOtherByte()
    {
        using PagedBytes paged = new();
        byte[] bytes = Encoding.UTF8.GetBytes("é");

        paged.Write(bytes, 0, 1);
        string first = paged.Take();
        paged.Write(bytes, 1, 1);
        paged.Flush();

        Assert.AreEqual(string.Empty, first);
        Assert.AreEqual("é", paged.Take());
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Write_AheadOfThePager_WaitsUntilTakenOrRefused(bool refuses)
    {
        using PagedBytes paged = new();
        paged.Write(new byte[PagedBytes.Limit]);
        Task write = Task.Factory.StartNew(() => paged.Write([1]), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

        bool endedEarly = await Task.WhenAny(write, Task.Delay(TimeSpan.FromMilliseconds(50))) == write;
        if (refuses)
        {
            paged.Refuse();
            _ = await Assert.ThrowsExactlyAsync<IOException>(() => write);
        }
        else
        {
            _ = paged.Take();
            await write;
            Assert.AreEqual("\u0001", paged.Take());
        }

        Assert.IsFalse(endedEarly);
    }

    [TestMethod]
    public void PagedBytes_IsWriteOnly()
    {
        using PagedBytes paged = new();

        Assert.IsTrue(paged.CanWrite);
        Assert.IsFalse(paged.CanRead);
        Assert.IsFalse(paged.CanSeek);
        _ = Assert.ThrowsExactly<NotSupportedException>(() => paged.Length);
        _ = Assert.ThrowsExactly<NotSupportedException>(() => paged.Position);
        _ = Assert.ThrowsExactly<NotSupportedException>(() => paged.Position = 0);
        _ = Assert.ThrowsExactly<NotSupportedException>(() => paged.Read(new byte[1], 0, 1));
        _ = Assert.ThrowsExactly<NotSupportedException>(() => paged.Seek(0, SeekOrigin.Begin));
        _ = Assert.ThrowsExactly<NotSupportedException>(() => paged.SetLength(0));
        paged.Refuse();
        _ = Assert.ThrowsExactly<IOException>(() => paged.Write([1]));
    }
}
