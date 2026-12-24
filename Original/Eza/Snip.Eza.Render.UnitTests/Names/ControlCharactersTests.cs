using System.Globalization;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Names;

namespace Snip.Eza.Render.UnitTests.Names;

// Every expected text below was measured on eza 0.23.5 (Linux x86_64).
[TestClass]
public sealed class ControlCharactersTests
{
    private static readonly AnsiStyle Name = new(AnsiAttributes.Bold, "34");
    private static readonly AnsiStyle Escape = new(AnsiAttributes.None, "31");

    [TestMethod]
    public void Escape_EveryC0ControlAndDel_IsWrittenVisibly()
    {
        foreach (int control in Enumerable.Range(1, 31).Append(0x7F))
        {
            string expected = control switch
            {
                0x09 => "\\t",
                0x0A => "\\n",
                0x0D => "\\r",
                _ => "\\u{" + control.ToString("x", CultureInfo.InvariantCulture) + "}",
            };

            string escaped = ControlCharacters.Escape("a" + (char)control + "z");

            Assert.AreEqual("a" + expected + "z", escaped);
        }
    }

    [TestMethod]
    public void Escape_EveryC1Control_IsLeftAsEzaLeavesIt()
    {
        foreach (int control in Enumerable.Range(0x80, 32))
        {
            string name = "a" + (char)control + "z";

            string escaped = ControlCharacters.Escape(name);

            Assert.AreEqual(name, escaped);
        }
    }

    [TestMethod]
    [DataRow("back\\slash")]
    [DataRow("dq\"x")]
    [DataRow("\u00A0\u00AD\u0301\u0378\u200B\u202E\u2028\uE000\uFEFF")]
    [DataRow("")]
    public void Escape_NoControlCharacter_ReturnsTheText(string name)
    {
        string escaped = ControlCharacters.Escape(name);

        Assert.AreEqual(name, escaped);
    }

    [TestMethod]
    public void Spans_ControlsBetweenOrdinaryCharacters_JoinsNeighbouringControlsInOneSpan()
    {
        (string Text, AnsiStyle Style)[] spans = [.. ControlCharacters.Spans("a\u0001\u0002b\u0003", Name, Escape)];

        CollectionAssert.AreEqual(new[] { ("a", Name), ("\\u{1}\\u{2}", Escape), ("b", Name), ("\\u{3}", Escape) }, spans);
    }

    [TestMethod]
    public void Spans_EmptyText_HasNone()
    {
        Assert.IsEmpty(ControlCharacters.Spans(string.Empty, Name, Escape));
    }
}
