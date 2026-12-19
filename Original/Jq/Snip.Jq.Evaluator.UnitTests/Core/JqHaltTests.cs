using Snip.Jq.Evaluator.Core;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// The halt a program raises carries its exit code and the value to report.
/// </summary>
[TestClass]
public sealed class JqHaltTests
{
    [TestMethod]
    public void Constructor_CodeAndValue_KeepsThem()
    {
        JqHalt halt = new(3, JqValue.True);

        Assert.AreEqual(3, halt.ExitCode);
        Assert.AreSame(JqValue.True, halt.Value);
        Assert.AreEqual("jq halted with exit code 3", halt.Message);
        Assert.ThrowsExactly<ArgumentNullException>(() => new JqHalt(0, null!));
    }
}
