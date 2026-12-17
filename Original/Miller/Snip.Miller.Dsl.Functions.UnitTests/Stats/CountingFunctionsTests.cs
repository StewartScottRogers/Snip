using static Snip.Miller.Dsl.Functions.StatsFunctions.StatsCalls;

namespace Snip.Miller.Dsl.Functions.StatsFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class CountingFunctionsTests
{
    [TestMethod]
    public void Count_ArrayMapAndEmpty_GivesElementCount()
    {
        Assert.AreEqual("3", Print("count", Numbers("1", "2", "3")));
        Assert.AreEqual("2", Print("count", Map(("a", Number("1")), ("b", Number("2")))));
        Assert.AreEqual(0L, Call("count", Array()).IntValue);
    }

    [TestMethod]
    public void NullCount_CountsEmptyValues()
    {
        Assert.AreEqual("2", Print("null_count", Array(Number("1"), Text(""), Text("x"), Text(""))));
        Assert.AreEqual("0", Print("null_count", Map()));
    }

    [TestMethod]
    public void DistinctCount_GroupsByText()
    {
        // distinct_count([1,1,2,"1",1.0]) is 3: the int 1 and the string "1" share a text; 1.0 does not.
        Assert.AreEqual("3", Print("distinct_count", Array(Number("1"), Number("1"), Number("2"), Text("1"), Number("1.0"))));
        Assert.AreEqual("1", Print("distinct_count", Map(("a", Number("1")), ("b", Number("1")))));
        Assert.AreEqual("2", Print("distinct_count", Array(Numbers("1"), Numbers("1"), Map())));
        Assert.AreEqual("1", Print("distinct_count", Array(Text("[1]"), Numbers("1"))));
    }

    [TestMethod]
    [DataRow("mode", new[] { "3", "3", "4", "4", "4" }, "4")]
    [DataRow("mode", new[] { "3", "3", "4", "4" }, "3")]
    [DataRow("mode", new[] { "1", "1.0", "1.0" }, "1.0")]
    [DataRow("antimode", new[] { "3", "3", "4", "4", "4" }, "3")]
    [DataRow("antimode", new[] { "3", "4" }, "3")]
    public void ModeAndAntimode_TiesKeepTheFirstSeen(string name, string[] numbers, string expected) =>
        Assert.AreEqual(expected, Print(name, Numbers(numbers)));

    [TestMethod]
    public void Mode_KeepsTheRepresentativesType()
    {
        Assert.AreEqual(MillerValueKind.Int, Call("mode", Numbers("1", "1", "2")).Kind);
        Assert.AreEqual("y", Print("mode", Map(("a", Text("x")), ("b", Text("y")), ("c", Text("y")))));
        Assert.AreEqual("a", Print("mode", Array(Text("a"), Text("b"))));
        Assert.AreEqual("[1]", Print("mode", Array(Numbers("1"), Numbers("1"), Number("2"))));
    }

    [TestMethod]
    public void ModeAndAntimode_NoElements_GiveEmpty()
    {
        Assert.AreSame(MillerValue.Empty, Call("mode", Array()));
        Assert.AreSame(MillerValue.Empty, Call("antimode", Map()));
    }
}
