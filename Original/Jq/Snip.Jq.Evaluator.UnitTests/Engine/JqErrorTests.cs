using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.UnitTests.Engine;

[TestClass]
public sealed class JqErrorTests
{
    [TestMethod]
    public void AStringErrorIsReportedAsItsText()
    {
        JqError error = new("boom");

        Assert.IsTrue(error.IsString);
        Assert.AreEqual("boom", error.Message);
        Assert.AreEqual("boom", ((JqString)error.Value).Value);
    }

    [TestMethod]
    public void AnyOtherErrorIsReportedAsCompactJson()
    {
        JqError error = new(new JqArray([JqValue.Null]));

        Assert.IsFalse(error.IsString);
        Assert.AreEqual("[null]", error.Message);
        Assert.ThrowsExactly<ArgumentNullException>(() => new JqError((JqValue)null!));
    }
}
