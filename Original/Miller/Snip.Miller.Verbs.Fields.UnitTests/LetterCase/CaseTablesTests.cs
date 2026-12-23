using System.Text;

namespace Snip.Miller.Verbs.Fields.LetterCase;

[TestClass]
public sealed class CaseTablesTests
{
    [TestMethod]
    [DataRow(0x00, CaseClass.Break)]
    [DataRow('0', CaseClass.None)]
    [DataRow('A', CaseClass.Cased)]
    [DataRow('\'', CaseClass.CaseIgnorable | CaseClass.MidWord)]
    [DataRow(0x0301, CaseClass.CaseIgnorable)]
    [DataRow(0x02B0, CaseClass.Cased | CaseClass.CaseIgnorable)]
    [DataRow(0x200B, CaseClass.CaseIgnorable | CaseClass.Break)]
    [DataRow(0x10FFFF, CaseClass.Break)]
    public void Of_CodePoint_GivesItsClass(int codePoint, object expected) => Assert.AreEqual((CaseClass)expected, CaseClassRuns.Of(codePoint));

    [TestMethod]
    [DataRow('a', 'A')]
    [DataRow('A', 'A')]
    [DataRow(0x0101, 0x0100, DisplayName = "every second letter")]
    [DataRow(0x0102, 0x0102, DisplayName = "between two letters of a range")]
    [DataRow(0x00DF, 0x00DF)]
    [DataRow(0x10FFFF, 0x10FFFF, DisplayName = "after the last range")]
    public void SimpleUpper_CodePoint_GivesOneCharacter(int codePoint, int expected) =>
        Assert.AreEqual(expected, CharacterCase.SimpleUpper(new Rune(codePoint)).Value);

    [TestMethod]
    [DataRow("SimpleCaseRanges.ToUpper")]
    [DataRow("SimpleCaseRanges.ToLower")]
    public void SimpleCaseRanges_AreInOrder(string table)
    {
        CaseRange[] ranges = table.EndsWith("ToUpper", StringComparison.Ordinal) ? SimpleCaseRanges.ToUpper : SimpleCaseRanges.ToLower;

        Assert.IsTrue(ranges.All(range => range.First <= range.Last));
        Assert.IsTrue(ranges.Zip(ranges.Skip(1)).All(pair => pair.First.Last < pair.Second.First));
    }
}
