using Snip.Bat.Decorations.Changes;

namespace Snip.Bat.Decorations.Tests.Changes;

/// <summary>Pins ChangeMap's group moves at the ends of a file.</summary>
[TestClass]
public sealed class ChangeMapTests
{
    [TestMethod]
    public void PreviousGroup_AtFirstGroup_IsFalse()
    {
        ChangeMap map = new([1, 2]);
        ChangeGroup group = map.FirstGroup();

        Assert.IsFalse(map.PreviousGroup(ref group));
    }

    [TestMethod]
    public void NextGroup_AtLastGroup_IsFalse()
    {
        ChangeMap map = new([1]);
        ChangeGroup group = map.FirstGroup();

        Assert.IsTrue(map.NextGroup(ref group));
        Assert.IsFalse(map.NextGroup(ref group));
    }

    [TestMethod]
    public void PreviousGroup_AfterChangedRun_SpansTheRun()
    {
        ChangeMap map = new([1, 2, 3]);
        map.Mark(0, true);
        map.Mark(1, true);
        ChangeGroup group = new(3, 3);

        Assert.IsTrue(map.PreviousGroup(ref group));
        Assert.AreEqual(new ChangeGroup(0, 2), group);
    }
}
