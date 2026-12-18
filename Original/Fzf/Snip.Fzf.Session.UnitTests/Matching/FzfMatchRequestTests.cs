using Snip.Fzf.Filter;
using Snip.Fzf.Session.Items;

namespace Snip.Fzf.Session.Matching;

[TestClass]
public sealed class FzfMatchRequestTests
{
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Sort_NotGiven_IsTheItemsSortSetting(bool sort)
    {
        FzfItemSnapshot snapshot = new FzfItemStore(new FzfFilterSettings { Sort = sort }).Snapshot();

        FzfMatchRequest request = new(snapshot, "q");

        Assert.AreEqual(sort, request.Sort);
        Assert.IsFalse(request.IsFinal);
        Assert.IsFalse(request.SearchPaused);
        Assert.AreEqual(default, request.Revision);
    }

    [TestMethod]
    public void Constructor_NullArguments_Throw()
    {
        FzfItemSnapshot snapshot = new FzfItemStore(new FzfFilterSettings()).Snapshot();

        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfMatchRequest(null!, "q"));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfMatchRequest(snapshot, null!));
    }
}
