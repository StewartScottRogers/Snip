using System.Text;
using Snip.Ripgrep.Printer.Json;
using Snip.Ripgrep.Printer.Standard;
using Snip.Ripgrep.Printer.UnitTests.Standard;

namespace Snip.Ripgrep.Printer.UnitTests.Json;

/// <summary>Pins how <c>rg -U --json</c> 16.0.0 splits the lines of matches into messages.</summary>
[TestClass]
public sealed class MatchedLineGroupsTests
{
    [TestMethod]
    public void Split_Block_KeepsOnlyLinesOneMatchCrossesTogether()
    {
        // rg -U --json "one\nbeta|end" on lines 1 to 5 of a.txt.
        SearchedLine block = PrinterFixture.Line(1, 0, "one\nbeta\ntwo one\nbeta x\nend", (0, 8), (13, 21), (24, 27)) with { LineCount = 5 };

        Assert.AreEqual("1@0 one,beta, 0-8|3@9 two one,beta x, 4-12|5@24 end 0-3", Describe(MatchedLineGroups.Split(block, (byte)'\n')));
    }

    [TestMethod]
    public void Split_LinesWithoutAMatchCrossingThem_StandAlone()
    {
        SearchedLine block = PrinterFixture.Line(4, 10, "a\0b\0\0", (0, 0), (0, 1), (2, 4)) with { LineCount = 3 };

        Assert.AreEqual("4@10 a. 0-0 0-1|5@12 b. 0-2|6@14 .", Describe(MatchedLineGroups.Split(block, 0)));
    }

    [TestMethod]
    public void Print_BlockOfTwoMatches_WritesOneMessageForEach()
    {
        using MemoryStream stream = new();
        JsonPrinter printer = new(stream, new SteppingTimeProvider());

        printer.Print(PrinterFixture.File("a.txt", 28, default, PrinterFixture.Line(1, 0, "one\nbeta\ntwo one\nbeta x\n", (0, 8), (13, 21)) with { LineCount = 4 }));

        string[] messages = Encoding.UTF8.GetString(stream.ToArray()).Split('\n');
        Assert.AreEqual(
            "{\"type\":\"match\",\"data\":{\"path\":{\"text\":\"a.txt\"},\"lines\":{\"text\":\"one\\nbeta\\n\"},\"line_number\":1,\"absolute_offset\":0,\"submatches\":[{\"match\":{\"text\":\"one\\nbeta\"},\"start\":0,\"end\":8}]}}",
            messages[1]);
        Assert.AreEqual(
            "{\"type\":\"match\",\"data\":{\"path\":{\"text\":\"a.txt\"},\"lines\":{\"text\":\"two one\\nbeta x\\n\"},\"line_number\":3,\"absolute_offset\":9,\"submatches\":[{\"match\":{\"text\":\"one\\nbeta\"},\"start\":4,\"end\":12}]}}",
            messages[2]);
        StringAssert.Contains(messages[3], "\"matched_lines\":4,\"matches\":2}");
    }

    [TestMethod]
    public void Print_OnlyContext_WritesTheFileWithoutAMatch()
    {
        // rg -U --json -B1 "\z" a.txt prints the last line as context, and counts no file with a match.
        using MemoryStream stream = new();
        JsonPrinter printer = new(stream, new SteppingTimeProvider());

        printer.Print(PrinterFixture.File("a.txt", 28, default, PrinterFixture.Context(5, 24, "end\n")));

        string text = Encoding.UTF8.GetString(stream.ToArray());
        StringAssert.StartsWith(text, "{\"type\":\"begin\",");
        StringAssert.Contains(text, "\"searches_with_match\":0,");
        Assert.AreEqual(0L, printer.Statistics.FilesWithMatches);
    }

    private static string Describe(IEnumerable<SearchedLine> groups) => string.Join('|', groups.Select(group =>
        $"{group.LineNumber}@{group.AbsoluteOffset} {Encoding.UTF8.GetString(group.Bytes).Replace('\n', ',').Replace('\0', '.')}"
        + string.Concat(group.Matches.Select(match => $" {match.Start}-{match.End}"))));
}
