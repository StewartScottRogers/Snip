namespace Snip.Miller.Verbs.Basic;

[TestClass]
public sealed class NaturalOrderTests
{
    [TestMethod]
    [DataRow("a2", "a10", true)]
    [DataRow("a10", "a2", false)]
    [DataRow("a", "a1", true)]
    [DataRow("a1", "a", false)]
    [DataRow("01", "1", true)]
    [DataRow("1", "01", true)]
    [DataRow("a1b", "a1c", true)]
    [DataRow("a1b", "a1", false)]
    [DataRow("b", "a", false)]
    [DataRow("99999999999999999999", "100000000000000000000", false)]
    [DataRow("", "a", false)]
    [DataRow("a", "", false)]
    public void Precedes_Strings_AnswersAsNatsort(string left, string right, bool expected)
    {
        bool precedes = NaturalOrder.Precedes(left, right);

        Assert.AreEqual(expected, precedes);
    }
}
