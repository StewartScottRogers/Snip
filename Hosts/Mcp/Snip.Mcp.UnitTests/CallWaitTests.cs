namespace Snip.Mcp;

/// <summary>A command that waits is told from one that works, however slowly it does (ADR-0459).</summary>
[TestClass]
public sealed class CallWaitTests
{
    [TestMethod]
    [DataRow(0)]
    [DataRow(8)]
    public void HasLastedTooLong_LessThanFiftyMillisecondsOfWork_IsTrueAtTheSixthSample(int millisecondsEachSample)
    {
        Assert.AreEqual(6, CountSamples(sample => sample * millisecondsEachSample));
    }

    [TestMethod]
    public void HasLastedTooLong_FiftyMillisecondsInEverySixSamples_IsNeverTrue()
    {
        Assert.IsNull(CountSamples(sample => sample / 6 * 50));
    }

    [TestMethod]
    public void HasLastedTooLong_WorkAndThenAWait_CountsFromTheLastWork()
    {
        Assert.AreEqual(16, CountSamples(sample => Math.Min(sample, 10) * 1000));
    }

    // ADR-0580: two hours of samples, five seconds apart, however much the command works.
    [TestMethod]
    public void HasRunTooLong_WorkAtEverySample_IsTrueFromTheSampleThatEndsTheSecondHour()
    {
        CallWait wait = new();
        for (int sample = 1; sample < 1440; sample++)
        {
            wait.HasLastedTooLong(TimeSpan.FromSeconds(sample));
        }

        Assert.IsFalse(wait.HasRunTooLong);
        wait.HasLastedTooLong(TimeSpan.FromSeconds(1440));
        Assert.IsTrue(wait.HasRunTooLong);
    }

    // The first sample that says so, or null when none of a thousand does.
    private static int? CountSamples(Func<int, int> millisecondsAtSample)
    {
        CallWait wait = new();
        for (int sample = 1; sample <= 1000; sample++)
        {
            if (wait.HasLastedTooLong(TimeSpan.FromMilliseconds(millisecondsAtSample(sample))))
            {
                return sample;
            }
        }

        return null;
    }
}
