namespace Snip.Miller.Verbs.Stats.Parsing;

[TestClass]
public sealed class VerbArgumentCursorTests
{
    [TestMethod]
    [DataRow("--")]
    [DataRow("then")]
    [DataRow("")]
    public void TryTakeFlag_EndOfFlags_StopsWithoutTakingIt(string argument)
    {
        VerbArgumentCursor cursor = new(["mlr", "count", argument], 1);

        bool taken = cursor.TryTakeFlag(out string flag);

        Assert.IsFalse(taken);
        Assert.AreEqual(string.Empty, flag);
        Assert.AreEqual(2, cursor.Index);
    }

    [TestMethod]
    public void TryTakeFlag_NoArgumentsLeft_Stops()
    {
        VerbArgumentCursor cursor = new(["mlr", "count"], 1);

        bool taken = cursor.TryTakeFlag(out _);

        Assert.IsFalse(taken);
    }

    [TestMethod]
    public void ReadStringList_EmptyValue_IsEmptyList()
    {
        VerbArgumentCursor cursor = new(["mlr", "count", "-g", string.Empty], 1);
        cursor.TryTakeFlag(out string flag);

        IReadOnlyList<string> names = cursor.ReadStringList(flag);

        Assert.IsEmpty(names);
    }

    [TestMethod]
    public void ReadStringList_CommaSeparatedValue_IsSplit()
    {
        VerbArgumentCursor cursor = new(["mlr", "count", "-g", "a,b"], 1);
        cursor.TryTakeFlag(out string flag);

        IReadOnlyList<string> names = cursor.ReadStringList(flag);

        CollectionAssert.AreEqual(new[] { "a", "b" }, names.ToArray());
    }
}
