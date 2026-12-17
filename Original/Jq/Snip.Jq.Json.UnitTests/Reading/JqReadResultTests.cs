using Snip.Jq.Json.Values;

namespace Snip.Jq.Json.Reading;

[TestClass]
public sealed class JqReadResultTests
{
    [TestMethod]
    public void FromValueAndFromError_KeepWhatTheyAreGiven()
    {
        JqReadResult value = JqReadResult.FromValue(JqValue.Null);
        JqReadResult error = JqReadResult.FromError("bad");

        Assert.AreEqual(JqReadOutcome.Value, value.Outcome);
        Assert.AreSame(JqValue.Null, value.Value);
        Assert.IsNull(value.ErrorMessage);
        Assert.AreEqual(JqReadOutcome.Error, error.Outcome);
        Assert.AreEqual("bad", error.ErrorMessage);
        Assert.IsNull(error.Value);
    }

    [TestMethod]
    public void FromValueAndFromError_Null_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => JqReadResult.FromValue(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => JqReadResult.FromError(null!));
    }
}
