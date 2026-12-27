using Snip.Eza.Metadata;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Names;
using Snip.Eza.Render.Names.Links;

namespace Snip.Eza.Render.UnitTests.Names;

// At a terminal the C1 controls are escaped as eza 0.23.5 escapes the C0 controls (ADR-0415); elsewhere they are eza's bytes.
[TestClass]
public sealed class TerminalControlCharacterTests
{
    private static readonly AnsiStyle Name = new(AnsiAttributes.None, "36");
    private static readonly AnsiStyle Parent = new(AnsiAttributes.None, "34");
    private static readonly AnsiStyle Escape = new(AnsiAttributes.None, "31");
    private static readonly NameSettings Terminal = NameSettings.Default with { OutputIsTerminal = true };

    [TestMethod]
    [DataRow(0x80, "\\u{80}")]
    [DataRow(0x85, "\\u{85}")]
    [DataRow(0x9B, "\\u{9b}")]
    [DataRow(0x9F, "\\u{9f}")]
    public void Render_C1InAName_IsAnEscapeAtATerminalAndEzasBytesElsewhere(int control, string escape)
    {
        EntryName entry = File("a" + (char)control + "z");

        GridCell terminal = NameCell.Render(entry, Terminal, AnsiStyle.Plain);
        GridCell pipe = NameCell.Render(entry, NameSettings.Default, AnsiStyle.Plain);

        Assert.AreEqual(new GridCell("a" + escape + "z", 2 + escape.Length), terminal);
        Assert.AreEqual(new GridCell("a" + (char)control + "z", 2), pipe);
    }

    [TestMethod]
    public void Render_C1InANameAndItsParentWithColour_PaintsTheEscapesCc()
    {
        EntryName entry = File("a\u009bz") with { Parent = "p\u0085/" };

        GridCell terminal = NameCell.Render(entry, Terminal, Name, parentStyle: Parent, escapeStyle: Escape);
        GridCell pipe = NameCell.Render(entry, NameSettings.Default, Name, parentStyle: Parent, escapeStyle: Escape);

        Assert.AreEqual("\u001b[34mp\u001b[31m\\u{85}\u001b[34m/\u001b[36ma\u001b[31m\\u{9b}\u001b[36mz\u001b[0m", terminal.Text);
        Assert.AreEqual(16, terminal.DisplayWidth);
        Assert.AreEqual("\u001b[34mp\u0085/\u001b[36ma\u009bz\u001b[0m", pipe.Text);
    }

    // Measured on eza 0.23.5 (Linux x86_64): a FILE's parent has its C0 controls painted cc, as a name's.
    [TestMethod]
    public void Render_C0InAParentWithColour_PaintsTheEscapeCcAsEzaDoes()
    {
        EntryName entry = File("f") with { Parent = "d\u001bx/" };

        GridCell cell = NameCell.Render(entry, NameSettings.Default, AnsiStyle.Plain, parentStyle: Name, escapeStyle: Escape);

        Assert.AreEqual("\u001b[36md\u001b[31m\\u{1b}\u001b[36mx/\u001b[0mf", cell.Text);
    }

    [TestMethod]
    public void Render_C1InAnAbsolutePathAndAParent_AreEscapesAtATerminalWithoutColour()
    {
        EntryName entry = new("n", EntryKind.File, "/d\u009f/n", null) { Parent = "p\u0085/" };

        GridCell absolute = NameCell.Render(entry, Terminal with { Absolute = AbsoluteMode.On }, AnsiStyle.Plain);

        Assert.AreEqual("p\\u{85}//d\\u{9f}/n", absolute.Text);
    }

    [TestMethod]
    [DataRow(true, "l -> d\\u{85}/t\\u{9b}")]
    [DataRow(false, "l -> d\u0085/t\u009b")]
    public void Render_C1InALinksTarget_IsAnEscapeAtATerminalAlone(bool isTerminal, string expected)
    {
        LinkTarget target = new("d\u0085/t\u009b", EntryKind.File, false);

        GridCell cell = LinkNameCell.Render(File("l"), target, NameSettings.Default with { OutputIsTerminal = isTerminal }, AnsiStyle.Plain, AnsiStyle.Plain, LinkStyles.Plain, LinkPathFlavour.Unix);

        Assert.AreEqual(expected, cell.Text);
    }

    [TestMethod]
    [DataRow(true, "l -> no\\u{9f}")]
    [DataRow(false, "l -> no\u009f")]
    public void Render_C1InABrokenLinksTarget_IsAnEscapeAtATerminalAlone(bool isTerminal, string expected)
    {
        LinkTarget target = new("no\u009f", EntryKind.Symlink, true);

        GridCell cell = LinkNameCell.Render(File("l"), target, NameSettings.Default with { OutputIsTerminal = isTerminal }, AnsiStyle.Plain, AnsiStyle.Plain, LinkStyles.Plain, LinkPathFlavour.Unix);

        Assert.AreEqual(expected, cell.Text);
    }

    [TestMethod]
    public void Apply_AHeading_EscapesC1OnlyWhenAsked()
    {
        Assert.AreEqual("'a \\u{85}\\u{9b}'", NameQuoting.Apply("a \u0085\u009b", quote: true, escapesC1: true));
        Assert.AreEqual("'a \u0085\u009b'", NameQuoting.Apply("a \u0085\u009b", quote: true));
    }

    [TestMethod]
    [DataRow(0x85, "\\u{85}")]
    [DataRow(0x9B, "\\u{9b}")]
    [DataRow(0x9F, "\\u{9f}")]
    public void Render_C1InAParentALinkAndItsTargetWithColour_IsAnEscapeAtATerminalAlone(int control, string escape)
    {
        string raw = ((char)control).ToString();
        EntryName link = File("n" + raw) with { Parent = "p" + raw + "/" };
        LinkTarget resolving = new("d" + raw + "/t" + raw, EntryKind.File, false);
        LinkTarget broken = new("b" + raw, EntryKind.Symlink, true);
        LinkStyles styles = new(Name, Name, Parent, Name, Escape, Escape);

        foreach (LinkTarget target in new[] { resolving, broken })
        {
            string terminal = LinkNameCell.Render(link, target, Terminal, Name, Name, styles, LinkPathFlavour.Unix).Text;
            string pipe = LinkNameCell.Render(link, target, NameSettings.Default, Name, Name, styles, LinkPathFlavour.Unix).Text;

            Assert.DoesNotContain(raw, terminal);
            Assert.Contains("\u001b[31m" + escape, terminal);
            Assert.Contains("n" + raw, pipe);
            Assert.DoesNotContain(escape, pipe);
            string plain = LinkNameCell.Render(link, target, Terminal, AnsiStyle.Plain, AnsiStyle.Plain, LinkStyles.Plain, LinkPathFlavour.Unix).Text;
            Assert.DoesNotContain(raw, plain);
            Assert.Contains("p" + escape + "/n" + escape + " -> ", plain);
        }

        Assert.AreEqual("'h " + escape + "'", NameQuoting.Apply("h " + raw, quote: true, escapesC1: true));
        Assert.AreEqual("'h " + raw + "'", NameQuoting.Apply("h " + raw, quote: true));
    }

    private static EntryName File(string name) => new(name, EntryKind.File, name, null);
}
