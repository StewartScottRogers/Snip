using System.Collections;

namespace Snip.Miller.Formats.Yaml.Input;

[TestClass]
public sealed class NestedStepsTests
{
    private static IEnumerator CountDown(int levels, List<int> ended)
    {
        yield return null;
        yield return levels == 0 ? null : CountDown(levels - 1, ended);
        ended.Add(levels);
    }

    [TestMethod]
    public void Run_CallsInsideCalls_EndsTheInnermostFirst()
    {
        List<int> ended = [];

        NestedSteps.Run(CountDown(200_000, ended));

        Assert.IsTrue(ended.SequenceEqual(Enumerable.Range(0, 200_001)));
    }

    [TestMethod]
    public void Run_NoCall_DoesNothing() => NestedSteps.Run(null);
}
