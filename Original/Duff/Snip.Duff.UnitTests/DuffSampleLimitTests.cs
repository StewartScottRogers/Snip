namespace Snip.Duff;

// duff 0.5.2 src/duff.c case 'l': strtoull(optarg, &temp, 10), invalid when temp == optarg or errno is ERANGE.
[TestClass]
public sealed class DuffSampleLimitTests
{
    [TestMethod]
    [DataRow("4096", 4096L)]
    [DataRow(" \t+12kb", 12L)]
    [DataRow("-5", -5L)]
    [DataRow("18446744073709551615", -1L)]
    [DataRow("0", 0L)]
    public void TryParse_AcceptsWhatStrtoullAccepts(string text, long expected)
    {
        Assert.IsTrue(DuffSampleLimit.TryParse(text, out long limit));
        Assert.AreEqual(expected, limit);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("k")]
    [DataRow("-")]
    [DataRow("\v\f\r\n")]
    [DataRow("18446744073709551616")]
    [DataRow("99999999999999999999")]
    public void TryParse_RefusesNoDigitsAndOverflow(string text)
    {
        Assert.IsFalse(DuffSampleLimit.TryParse(text, out _));
    }
}
