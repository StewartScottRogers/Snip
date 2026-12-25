using System.Text.RegularExpressions;
using Snip.Jq.Builtins.Strings.Oniguruma;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Strings.UnitTests.Oniguruma;

/// <summary>Questions to a regular expression in a run that may be cancelled (ADR-0439).</summary>
[TestClass]
public sealed class JqRegexPatienceTests
{
    [TestMethod]
    public void FirstLimit_RunThatNothingCancels_IsNone()
    {
        using CancellationTokenSource cancelling = new();

        Assert.AreEqual(Regex.InfiniteMatchTimeout, JqRegexPatience.FirstLimit(CancellationToken.None));
        Assert.AreEqual(TimeSpan.FromMilliseconds(100), JqRegexPatience.FirstLimit(cancelling.Token));
    }

    [TestMethod]
    public void Ask_TakesTooLong_AsksAgainWithTwiceTheLimit()
    {
        using CancellationTokenSource cancelling = new();
        List<double> limits = [];

        string answer = JqRegexPatience.Ask(Compiled(TimeSpan.FromMilliseconds(100)), regex => Answer(limits, regex.Limit, after: 4), cancelling.Token);

        Assert.AreEqual("answer", answer);
        CollectionAssert.AreEqual(new double[] { 100, 200, 400, 800 }, limits);
    }

    [TestMethod]
    public void Ask_LongestLimit_IsAskedAgainWithTheSame()
    {
        using CancellationTokenSource cancelling = new();
        List<double> limits = [];

        JqRegexPatience.Ask(Compiled(TimeSpan.FromMilliseconds(1_500_000_000)), regex => Answer(limits, regex.Limit, after: 3), cancelling.Token);

        CollectionAssert.AreEqual(new double[] { 1_500_000_000, int.MaxValue - 1, int.MaxValue - 1 }, limits);
    }

    [TestMethod]
    [Timeout(120_000)]
    public void Ask_CancelledWhileAPatternWorks_Stops()
    {
        using CancellationTokenSource cancelling = new();
        using ManualResetEventSlim never = new();

        Assert.ThrowsExactly<OperationCanceledException>(() => JqRegexPatience.Ask<int>(
            Compiled(TimeSpan.FromMilliseconds(100)),
            regex =>
            {
                if (regex.Limit > TimeSpan.FromMilliseconds(100))
                {
                    cancelling.Cancel();
                    never.Wait(TimeSpan.FromSeconds(1));
                }

                throw new RegexMatchTimeoutException();
            },
            cancelling.Token));
    }

    [TestMethod]
    public void Ask_CancelledBefore_DoesNotAsk() =>
        Assert.ThrowsExactly<OperationCanceledException>(
            () => JqRegexPatience.Ask<int>(Compiled(TimeSpan.FromMilliseconds(100)), _ => throw new NotSupportedException(), new CancellationToken(canceled: true)));

    /// <summary>Every pattern made from the one compiled has its limit.</summary>
    [TestMethod]
    public void WithLimit_EveryPattern_HasTheLimit()
    {
        TimeSpan limit = TimeSpan.FromMilliseconds(300);

        JqCompiledRegex regex = Compiled(TimeSpan.FromMilliseconds(100)).WithLimit(limit);

        Assert.AreEqual(limit, regex.Limit);
        foreach (Regex pattern in new[] { regex.Search, regex.Anchored, regex.AnchoredNotEmpty, regex.EndingBefore(1) })
        {
            Assert.AreEqual(limit, pattern.MatchTimeout);
        }
    }

    private static string Answer(List<double> limits, TimeSpan limit, int after)
    {
        limits.Add(limit.TotalMilliseconds);
        return limits.Count < after ? throw new RegexMatchTimeoutException() : "answer";
    }

    private static JqCompiledRegex Compiled(TimeSpan limit) => JqCompiledRegex.For("patience-a+", JqRegexModifiers.Parse(JqValue.Null), limit);
}
